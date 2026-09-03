"""
Extract vector value at validation locations
"""
import os
from pathlib import Path
import re
import tempfile
import zipfile

from cloudpathlib import CloudPath
import fiona
import geopandas as gpd
from logzero import logger
import pandas as pd

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import VALIDATION_FILE_MAPPING
from clms_vse.validation import utils
from clms_vse.validation.clms_vse_exception import ClmsVseException


def main(job_id: int, step_id: int) -> tuple[bool, None | str]:
    """
    Run extraction of map value from a vector layer by intersecting validation points with the containing polygon.
    """
    logger.info("--- Extract validation point values from product layer vectors ---")

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    # NOTE: Urban Atlas field to extract is code_<year>
    value_field = clms_vse_repo.get_job_validation_map_field_name(job_id)

    if not value_field:
        raise ClmsVseException(
            f"Cannot run vector extraction for job ID {job_id}. "
            f"The validation dataset does not have a map column configured. "
            f"This must be set in the Validation Datasets page."
        )

    # Get product layer dataset details
    logger.info("Retrieving product layer dataset details from database")
    product_layer_dataset_access = clms_vse_repo.get_job_product_layer_dataset_access_details(job_id)
    product_layer_dataset_container = utils.get_product_layer_container(product_layer_dataset_access)

    with tempfile.TemporaryDirectory() as tmp_dir:
        if product_layer_dataset_access.is_product_layer_data_compressed:
            # Get product layer dataset zip
            logger.info("Getting product layer dataset zip from container")
            product_layer_dataset_zip = utils.get_product_layer_dataset_zip(product_layer_dataset_container)

            # Extract vector files from product layer zip
            logger.info("Extracting vector files contained in the product layer dataset zip")
            vector_files = get_product_layer_vectors_in_zip(product_layer_dataset_zip, tmp_dir)
        else:
            # List vector files within container
            logger.info("Getting list of vector files contained in the product layer dataset container")
            vector_files = get_product_layer_vectors_in_container(product_layer_dataset_container,
                                                                  product_layer_dataset_access.years,
                                                                  product_layer_dataset_access.product_layer_version_and_revision)

        if not vector_files:
            raise ClmsVseException("No vector files found to extract data from")

        # Get validation files
        logger.info("Retrieving validation filepaths from database")
        validation_filepaths = clms_vse_repo.get_job_validation_files(job_id)

        for file_type, validation_file in validation_filepaths.items():
            logger.info("Extracting values from vector layer(s) for validation file: %s", validation_file)
            extracted_validation_gdfs = intersect_validation_points_with_vector_layers(
                validation_file, vector_files, value_field)

            # Concatenate into a single layer with WGS84 projection
            logger.info("Create single extracted validation GeoDataFrame")
            extracted_validation_gdfs = [gdf.to_crs(4326) for gdf in extracted_validation_gdfs]
            extracted_validation_gdf = gpd.GeoDataFrame(pd.concat(extracted_validation_gdfs))

            # Save validation file with extracted values in internal VSE storage
            extracted_file_type = VALIDATION_FILE_MAPPING[file_type]
            filepath = utils.create_internal_data_s3_filepath()
            tmp_filepath = os.path.join(tmp_dir, filepath.name)
            logger.info(f"Saving extracted validation file to internal VSE: {filepath}")
            extracted_validation_gdf.to_file(tmp_filepath, driver='GPKG', index=False)
            filepath.upload_from(tmp_filepath)

            # Add file record to database
            logger.info(f"Adding extracted validation file record to database")
            display_name = f'{file_type.name}_{job_id}.gpkg'
            clms_vse_repo.insert_job_file(job_id, extracted_file_type, filepath, display_name)

    logger.info("--- End ---")

    return True, None


def get_product_layer_vectors_in_zip(filepath: Path | CloudPath, output_folder: str) -> list[str]:
    """
    Extract GPKG files from the product layer zip.
    """
    with zipfile.ZipFile(filepath) as f:
        namelist = f.namelist()

        pattern = re.compile(r'^.+\.gpkg$', re.IGNORECASE)
        vector_files = list(filter(pattern.match, namelist))

        for file in vector_files:
            f.extract(file, output_folder)

    gpkg_files = [os.path.join(output_folder, file) for file in vector_files]

    return gpkg_files


def get_product_layer_vectors_in_container(filepath: Path | CloudPath, years: str, version: str) -> list[str]:
    """
    Get list of GPKG vector files in container matching the specified version.
    The version pattern should be in the form: 'vXXrYY', case insensitive.
    """
    pattern_gpkg = f'*_?{years}_*{version}.gpkg'  # Case is ignored in Copernicus QC tool

    vector_files = list(filepath.glob(pattern_gpkg, case_sensitive=False))
    # TODO: converting to string might be an issue if reading from external bucket, we will need to have a different AWS session to read the gpkgs
    vector_files = [str(f) for f in vector_files]

    return vector_files


def intersect_validation_points_with_vector_layers(validation_file: Path | CloudPath, vector_files: list[Path | str],
                                                   value_field: str) -> list[gpd.GeoDataFrame]:
    """
    Extract values from multiple vector layers for each validation layer in a given validation file.

    For each point in the validation layer:
    - Intersects against all vector layers that share the same CRS as the validation layer.
    - Raises exception if conflicting values are assigned between vector layers.
    - Warns if multiple identical values are assigned between vector layers.
    """
    extracted_validation_gdfs = []
    used_vector_files = set()
    uid_field = utils.UID_FIELD

    for validation_layer in fiona.listlayers(str(validation_file)):
        logger.info("Processing validation layer: %s", validation_layer)
        validation_gdf = gpd.read_file(validation_file, layer=validation_layer)

        validation_crs = validation_gdf.crs

        if uid_field not in validation_gdf.columns:
            raise ClmsVseException(
                f"Validation layer '{validation_layer}' does not contain required UID field '{uid_field}'.")

        joined_dfs = []

        for vector_file in vector_files:
            logger.info("Extracting map values from vector file: %s", vector_file)

            vector_gdf = gpd.read_file(vector_file)
            vector_crs = vector_gdf.crs
            if vector_crs != validation_crs:
                logger.debug(
                    f"Skipping vector file '{vector_file}' due to CRS mismatch "
                    f"(validation layer '{validation_layer}' is {validation_crs}, vector is {vector_crs})."
                )
                continue

            used_vector_files.add(str(vector_file))

            joined = extract_value_by_point_intersection(vector_gdf, validation_gdf, value_field)

            non_null_rows = joined[pd.notna(joined[value_field])]
            joined_dfs.append(non_null_rows)

        # Check at least one vector layer has intersected the current validation layer
        if not joined_dfs:
            raise ClmsVseException(
                f"No vector files matched CRS {validation_crs} for validation layer '{validation_layer}'"
            )

        all_joined = pd.concat(joined_dfs, ignore_index=True)
        extracted_values = extract_single_point_values(all_joined, uid_field, value_field)

        # Map extracted values to the validation GeoDataFrame and fill missing values with 0
        validation_gdf[utils.MAP_COLUMN] = validation_gdf[uid_field].map(extracted_values).fillna(0)

        extracted_validation_gdfs.append(validation_gdf)

    return extracted_validation_gdfs


def extract_value_by_point_intersection(vector_gdf: gpd.GeoDataFrame, validation_gdf: gpd.GeoDataFrame,
                                        value_field: str) -> gpd.GeoDataFrame:
    """
    Spatially join validation points and vector features to extract values at each point.
    """
    if value_field not in vector_gdf.columns:
        raise ClmsVseException(f"Expected field '{value_field}' not found in the vector layer.")

    joined = gpd.sjoin(
        validation_gdf,
        vector_gdf[[value_field, 'geometry']],
        how='left',
        predicate='intersects'
    )

    result = joined[[utils.UID_FIELD, value_field]]
    return result


def extract_single_point_values(joined_df: pd.DataFrame, uid_field: str, value_field: str) -> dict:
    """
    Check that each point has at most one unique value. Warn if duplicated identical values. Raise if conflicting values found.
    """
    if value_field not in joined_df.columns:
        raise ValueError(f"Expected value field '{value_field}' not found in joined DataFrame")

    # Check if there are any conflicted values between duplicated points
    # Raise an exception as we don't know which value to take
    conflict_counts = joined_df.groupby(uid_field)[value_field].nunique()
    conflicting_uids = conflict_counts[conflict_counts > 1].index.tolist()

    if conflicting_uids:
        raise ClmsVseException(f"Conflicting values found for validation points: {conflicting_uids}")

    # Check for duplicated points with equal values
    # While duplicated, these don't affect the results as the values are the same so only log a warning
    dupes = joined_df.duplicated(subset=[uid_field, value_field], keep=False)
    for uid in joined_df.loc[dupes, uid_field].unique():
        val = joined_df.loc[joined_df[uid_field] == uid, value_field].iloc[0]
        logger.warning(f"Point with ID {uid} matched multiple vector layers with the same value: {val}")

    # Drop duplicate point IDs, keeping one copy
    deduplicated = joined_df.drop_duplicates(subset=[uid_field])

    # Convert to a dictionary of point UID to value
    single_point_values = deduplicated.set_index(uid_field)[value_field].to_dict()

    return single_point_values
