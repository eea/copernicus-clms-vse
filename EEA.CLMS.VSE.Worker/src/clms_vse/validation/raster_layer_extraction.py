"""
Extract raster value at validation locations

The extraction method depends on the product layer type as follows:

    - Categorical raster: Validation geometry is a point located on the northeast cell of the grid cell
                          Map value is extracted at the geometry location

    - Continuous raster: Validation geometry is a circle (radius is 2 raster cells) centred on the grid cell
                         Map value is the mean of the 16 pixels intersected by the circle excluding invalid values
                         If more pixels than the threshold are invalid, the map value is set to NaN

"""
import contextlib
import os
from pathlib import Path
import pyproj
import re
import tempfile
import zipfile

from cloudpathlib import CloudPath
import fiona
import geopandas as gpd
from logzero import logger
import numpy as np
import numpy.ma
from osgeo import gdal
import pandas as pd
import rasterio
import rasterio.session
import rasterstats
from rasterio import RasterioIOError
from rasterstats.io import Raster, read_features
from rasterstats.point import geom_xys
from shapely.geometry import shape


from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import VALIDATION_FILE_MAPPING
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.validation import utils
from clms_vse.validation.clms_vse_exception import ClmsVseException
from clms_vse.validation.product_layer import ProductLayer, PRODUCT_LAYER_EXCLUDED_VALUES


def main(job_id: int, step_id: int) -> tuple[bool, None | str]:
    """
    Run extraction of map value from raster layer at validation point location.
    """
    logger.info("--- Extract validation point values from product layer rasters ---")

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    # Get product layer dataset details
    logger.info("Retrieving product layer dataset details from database")
    product_layer_dataset_access = clms_vse_repo.get_job_product_layer_dataset_access_details(job_id)
    product_layer_dataset_container = utils.get_product_layer_container(product_layer_dataset_access)

    # Create AWS session if raster is stored in external S3, otherwise create null context
    # NOTE: endpoint ending with a slash leads to AccessDenied error when reading raster
    if not product_layer_dataset_access.is_using_internal_vse_service:
        aws_context = rasterio.Env(rasterio.session.AWSSession(
            endpoint_url=product_layer_dataset_access.external_file_endpoint.removeprefix('https://').rstrip('/'),
            aws_access_key_id=product_layer_dataset_access.external_access_key_id,
            aws_secret_access_key=product_layer_dataset_access.external_secret
        ))
    else:
        aws_context = contextlib.nullcontext()

    with tempfile.TemporaryDirectory() as tmp_dir:
        if product_layer_dataset_access.is_product_layer_data_compressed:
            # Get product layer dataset zip
            logger.info("Getting product layer dataset zip from container")
            product_layer_dataset_zip = utils.get_product_layer_dataset_zip(product_layer_dataset_container)

            # Extract rasters from product layer zip
            logger.info("Extracting list of rasters contained in the product layer dataset zip")
            rasters = get_product_layer_rasters_in_zip(product_layer_dataset_zip, tmp_dir)
        else:
            # List rasters within container
            logger.info("Getting list of rasters contained in the product layer dataset container")
            rasters = get_product_layer_rasters_in_container(product_layer_dataset_container,
                                                             product_layer_dataset_access.years,
                                                             product_layer_dataset_access.product_layer_version_and_revision)

        if not rasters:
            raise ClmsVseException("No rasters found to extract data from")

        logger.info("Getting product layer type")
        product_layer_type = clms_vse_repo.get_job_product_layer_type(job_id)

        logger.info("Getting product layer name")
        product_layer_name = clms_vse_repo.get_job_product_layer_name(job_id)

        # Get excluded values for product layer if defined
        logger.info("Getting excluded values for product layer")
        product_layer = ProductLayer(product_layer_name)
        if product_layer not in PRODUCT_LAYER_EXCLUDED_VALUES:
            raise ClmsVseException(f"Excluded values not defined for product layer: {product_layer.value}")
        excluded_values = PRODUCT_LAYER_EXCLUDED_VALUES[product_layer]

        # Get validation files
        logger.info("Retrieving validation filepaths from database")
        validation_filepaths = clms_vse_repo.get_job_validation_files(job_id)

        with aws_context:
            # Get raster CRS and create dictionary of rasters per CRS
            logger.info("Grouping rasters by projection")

            rasters_per_projection = group_rasters_by_projection(rasters,
                                                                 product_layer_dataset_access.is_using_internal_vse_service)

            # Create a VRT per projection as a VRT can't have multiple projections
            logger.info("Creating temporary virtual rasters")
            vrt_per_projection = create_vrt_per_projection(rasters_per_projection, tmp_dir)

        # Extract values from rasters
        for file_type, validation_file in validation_filepaths.items():
            logger.info("Extracting values from rasters for validation file: %s", validation_file)
            extracted_validation_gdfs = []
            for validation_layer in fiona.listlayers(str(validation_file)):
                logger.info(f"Processing validation layer: %s", validation_layer)
                validation_gdf = gpd.read_file(validation_file, layer=validation_layer)

                # Get VRT corresponding to layer projection
                layer_projection = validation_gdf.crs.name
                projection_vrt = vrt_per_projection[layer_projection]

                with aws_context:
                    # Extract map value from rasters, method depends on product layer type
                    logger.info("Extracting map value from rasters")
                    if product_layer_type == ProductLayerType.CategoricalRaster:
                        validation_gdf[utils.MAP_COLUMN] = extract_value_at_points(projection_vrt, validation_gdf)
                    else:
                        validation_gdf[utils.MAP_COLUMN] = extract_mean_value_in_polygons(projection_vrt, validation_gdf,
                                                                                          excluded_values)

                extracted_validation_gdfs.append(validation_gdf)

            # Concatenate into a single layer with WGS84 projection
            logger.info("Create single extracted validation GeoDataFrame")
            extracted_validation_gdfs = [gdf.to_crs(4326) for gdf in extracted_validation_gdfs]
            extracted_validation_gdf = gpd.GeoDataFrame(pd.concat(extracted_validation_gdfs))

            # Make exceptional change of value for CLCplus BB 2021 and 2023
            # NOTE: a new value 253 (Coastal seawater buffer) has been introduced to the CLCplus BB product layer from
            #       2021 and corresponds to 10 (Water) in validation datasets. For the analysis, 253 category should be
            #       considered to be a 10
            if product_layer == ProductLayer.ClcBbRaster and product_layer_dataset_access.years in ['2021', '2023']:
                mask_extracted_253 = extracted_validation_gdf[utils.MAP_COLUMN] == 253
                extracted_validation_gdf.loc[mask_extracted_253, utils.MAP_COLUMN] = 10

            # Save validation file with extracted values in internal vse storage
            extracted_file_type = VALIDATION_FILE_MAPPING[file_type]
            filepath = utils.create_internal_data_s3_filepath()
            tmp_filepath = os.path.join(tmp_dir, filepath.name)
            logger.info(f"Saving extracted validation file to internal vse: {filepath}")
            extracted_validation_gdf.to_file(tmp_filepath, driver='GPKG', index=False)
            filepath.upload_from(tmp_filepath)

            # Add file record to database
            logger.info(f"Adding extracted validation file record to database")
            display_name = f'{file_type.name}_{job_id}.gpkg'
            clms_vse_repo.insert_job_file(job_id, extracted_file_type, filepath, display_name)

    logger.info("--- End ---")

    return True, None


def get_product_layer_rasters_in_zip(filepath: Path | CloudPath, output_folder: str) -> list[str]:
    """
    Extract the rasters from the product layer zip
    """
    # Get list of files within zip filepath
    with zipfile.ZipFile(filepath) as f:
        namelist = f.namelist()

        # Extract TIF rasters from list of files
        pattern = re.compile(r'^.+\.tif$')
        tif_files = list(filter(pattern.match, namelist))

        for file in tif_files:
            f.extract(file, output_folder)

    tif_files = [os.path.join(output_folder, file) for file in tif_files]

    return tif_files


def get_product_layer_rasters_in_container(filepath: Path | CloudPath, years: str, version: str) -> list[str]:
    """
    Get list of rasters in container for specified years and version
    The patterns should have the following format:
        - years: 'YYYY' or 'YYYY-ZZZZ'
        - version: 'vXXrYY', case insensitive
    """
    pattern = f'*_?{years}_*{version}.tif'  # Case is ignored in Copernicus QC tool
    tif_files = filepath.glob(pattern, case_sensitive=False)  # Case is ignored in Copernicus QC tool

    # Convert to full path to be read by GDAL
    # See https://gdal.org/user/virtual_file_systems.html
    tif_files = [str(f).replace('s3://', '/vsis3/') for f in tif_files]

    return tif_files


def group_rasters_by_projection(rasters: list[str], is_using_internal_vse_service: bool) -> dict[str, list[str]]:
    """
    Get raster projection and create dictionary of raster per projection
    """
    rasters_per_projection = {}
    for raster in rasters:
        try:
            with rasterio.open(raster) as src:
                crs = src.crs
                # NOTE: converting to pyproj CRS as rasterio does not always recognise EPSG 3035 from raster
                projection_name = pyproj.CRS.from_wkt(crs.to_wkt()).name
                crs_rasters = rasters_per_projection.setdefault(projection_name, [])
                crs_rasters.append(raster)
        except RasterioIOError as e:
            # We only want to display the error to the user if they are able to do something about it
            # (They are using the external VSE service)
            if not is_using_internal_vse_service:
                raise ClmsVseException(f"Error opening raster {raster}: {e}") from e
            else:
                raise

    return rasters_per_projection


def create_vrt_per_projection(rasters_per_projection: dict[str, list[str]], output_folder: str) -> dict[str, str]:
    """
    Create a virtual raster (VRT) per projection
    """
    vrt_per_projection = {}
    for i, (projection, rasters) in enumerate(rasters_per_projection.items()):
        # Build VRT from rasters
        # NOTE: using the exception manager for GDAL to raise error encountered during VRT generation and setting strict
        #       to True to turn warnings into errors, otherwise it would fail silently
        #       https://gdal.org/en/latest/api/python/general.html#osgeo.gdal.ExceptionMgr
        with gdal.ExceptionMgr():
            logger.info("Building temporary VRT from rasters")
            raster_vrt = os.path.join(output_folder, f'tmp_vrt_{i}.vrt')
            vrt = gdal.BuildVRT(raster_vrt, rasters, strict=True)
            vrt = None  # Flush

        vrt_per_projection[projection] = raster_vrt

    return vrt_per_projection


def extract_value_at_points(raster: str, validation_gdf: gpd.GeoDataFrame) -> list:
    """
    Extract raster value at point location
    NOTE: based on rasterstats gen_point_query to extract nearest value, not reading mask it is removing 0 as a valid
          value
          https://github.com/perrygeo/python-rasterstats/blob/6a2769a78c783fd3a883812a9f924a521206ab26/src/rasterstats/point.py#L101
    """
    extracted_values = []
    features_iter = read_features(validation_gdf)

    with Raster(raster) as rast:
        for feat in features_iter:
            geom = shape(feat["geometry"])
            vals = []
            for x, y in geom_xys(geom):
                r, c = rast.index(x, y)
                window = ((int(r), int(r + 1)), (int(c), int(c + 1)))
                src_array = rast.read(window=window, boundless=True).array
                val = src_array[0, 0]
                vals.append(val.item())

            if len(vals) == 1:
                vals = vals[0]  # flatten single-element lists

            extracted_values.append(vals)

    return extracted_values


def extract_mean_value_in_polygons(raster: str, validation_gdf: gpd.GeoDataFrame, invalid_values: list[int]
                                   ) -> pd.Series:
    """
    Calculate the mean of the 16 values touched by the polygon excluding invalid values
    If the number of valid values is below the threshold, mean value is NaN
    """
    # Get expected cell count from raster resolution (10m = 16 cells, 5m = 64 cells, 2.5m = 256 cells etc.)
    with rasterio.open(raster) as src:
        resolution = src.res
    if resolution[0] != resolution[1]:
        raise ClmsVseException(f"Raster cell size is not square {resolution}")
    expected_num_cells = int((40 / round(resolution[0])) ** 2)
    pixel_num_threshold = int(expected_num_cells / 2)

    # NOTE: Using a negative buffer value of 0.1 as it is unlikely that rasters have a resolution around this value,
    #       otherwise buffer size should be set to some percentage of the grid resolution
    zonal_stats = rasterstats.zonal_stats(validation_gdf.buffer(-0.1), raster, stats='count',
                                          add_stats={'mean_excluding_invalid': lambda x: mean_excluding_invalid(x, invalid_values, pixel_num_threshold)},
                                          all_touched=True)
    stats_df = pd.DataFrame(zonal_stats)

    # Check the number of selected cells is correct
    if (stats_df['count'] > expected_num_cells).any():
        raise ClmsVseException(f"Too many values selected: {stats_df['count'].max()} - expected maximum {expected_num_cells}")

    return stats_df['mean_excluding_invalid']


def mean_excluding_invalid(masked_array: numpy.ma.MaskedArray, invalid_values: list[int],
                           pixel_num_threshold: int) -> float:
    """
    Calculate mean of values in masked array, excluding invalid values.
    If the number of valid values is below the threshold, then return np.nan
    """
    # Mask invalid values
    invalid_mask = numpy.isin(masked_array, invalid_values)
    masked_array[invalid_mask] = numpy.ma.masked

    # Mean is not calculated if the number of valid values is below threshold
    valid_count = (~masked_array.mask).sum()
    if valid_count < pixel_num_threshold:
        return np.nan

    return masked_array.mean()
