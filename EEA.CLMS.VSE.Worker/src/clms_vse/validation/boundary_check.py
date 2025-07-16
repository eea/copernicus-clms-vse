"""
Boundary check

- Get the boundary and validation files for a given job
- A validation file can have multiple layers as validation can include points extracted with multiple projections
- Looping through the validation files and layers, validation points are checked to be intersecting the boundary
"""
from pathlib import Path

from cloudpathlib import CloudPath
import fiona
import geopandas
from logzero import logger

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.validation.clms_vse_exception import ClmsVseException


def main(job_id: int, step_id: int) -> tuple[bool, None | str]:
    """
    Run boundary check getting the job boundary and validation file
    """
    logger.info("--- Run boundary check ---")

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    # Get validation and boundary files
    logger.info("Retrieving validation and boundary filepaths from database")
    validation_filepaths = clms_vse_repo.get_job_validation_files(job_id)
    boundary_filepath = clms_vse_repo.get_job_product_layer_boundary_file(job_id)

    # Check files exist
    logger.info("Checking input files are valid")
    check_input_files_are_valid(validation_filepaths.values(), boundary_filepath)

    # Check validation geometries are within boundary
    logger.info("Checking geometries are within boundary")
    for validation_filepath in validation_filepaths.values():
        for validation_layer in fiona.listlayers(str(validation_filepath)):
            check_geometries_are_intersecting_boundary(validation_filepath, validation_layer, boundary_filepath)

    logger.info("--- End ---")

    return True, None


def check_input_files_are_valid(validation_filepaths: list[CloudPath | Path], boundary_filepath: CloudPath | Path):
    """
    Check validation and boundary files are valid
    """
    # Check validation files exist
    for validation_filepath in validation_filepaths:
        if not validation_filepath.is_file():
            raise ClmsVseException(f"Validation file does not exist: {validation_filepath}")

    # Check validation file exists
    if not boundary_filepath.is_file():
        raise ClmsVseException(f"Boundary file does not exist: {boundary_filepath}")

    # Check boundary file contains a single layer
    # NOTE: convert Path or CloudPath to string as fiona won't accept CloudPath directly
    num_layers = len(fiona.listlayers(str(boundary_filepath)))
    if num_layers != 1:
        raise ClmsVseException(f"Boundary file contains {num_layers} layers (expected 1): {boundary_filepath}")


def check_geometries_are_intersecting_boundary(validation_filepath: CloudPath | Path, validation_layer: str,
                                               boundary_filepath: CloudPath | Path):
    """
    Check validation geometries are intersecting the boundaries
    """
    # Read validation and boundary files
    validation_gdf = geopandas.read_file(validation_filepath, layer=validation_layer)
    boundary_gdf = geopandas.read_file(boundary_filepath)

    # Reproject validation dataset to boundary CRS
    boundary_crs = boundary_gdf.crs
    validation_gdf = validation_gdf.to_crs(boundary_crs)

    # Get union of boundary geometries
    boundary = boundary_gdf.unary_union

    # Check validation geometries are intersecting the boundaries
    # NOTE: using spatial index to improve performance
    geom_within_boundary_idx = validation_gdf.sindex.query(boundary, predicate='intersects')
    if len(geom_within_boundary_idx) != len(validation_gdf):
        num_outside_of_bounds = len(validation_gdf) - len(geom_within_boundary_idx)
        raise ClmsVseException(f"Validation layer contains {num_outside_of_bounds} geometries that are fully outside the boundaries: {validation_filepath}/{validation_layer}")
