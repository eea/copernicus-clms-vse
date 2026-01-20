import os
from pathlib import Path
import uuid

from cloudpathlib import CloudPath, S3Client
import fiona
import geopandas as gpd
import pandas as pd

from clms_vse.validation.clms_vse_exception import ClmsVseException

INTERNAL_DATA_S3_BUCKET = os.environ['INTERNAL_DATA_S3_BUCKET']
INTERNAL_PRODUCT_LAYER_S3_BUCKET = os.environ['INTERNAL_PRODUCT_LAYER_S3_BUCKET']
MAP_COLUMN = 'Map'
VECTOR_FIELD_TO_EXTRACT = 'code_{year}'
UID_FIELD = 'POINT_ID'

# Primary colours - for use in CLMS
# NOTE: Colours from CLMS branding document, 
#       See: https://land.copernicus.eu/en/brand-guidelines/clms-brand-guidelines_february-2024.pdf/@@download/file
EC_BLUE = '#004494'
CLMS_GREEN = '#B0BF27'
BLACK = '#000000'
LIGHT_GREY = '#D3D3D3'

# Secondary colours - for use in graphs and figures only
CLMS_YELLOW = '#F5CE2A'
CLMS_DOLPHIN = '#4DAABD'
CLMS_DARK_DOLPHIN = '#2C85A4'
CLMS_PURPLE = '#615C9F'
CLMS_ORANGE = '#FA6E25'

# Report colours
REPORT_GREEN = '#C6EFCE'
REPORT_YELLOW = '#FFEB9C'
REPORT_RED = '#FF0000'

def get_internal_data_s3_path(key: str) -> CloudPath:
    """
    Get internal data S3 path from key
    """
    return CloudPath(f's3://{INTERNAL_DATA_S3_BUCKET}/{key}')


def get_internal_product_layer_s3_path(key: str) -> CloudPath:
    """
    Get internal product layer S3 path from key
    """
    return CloudPath(f's3://{INTERNAL_PRODUCT_LAYER_S3_BUCKET}/{key}')


def create_internal_data_s3_filepath() -> CloudPath:
    """
    Create guid filename and output filepath stored in internal data VSE bucket
    """
    file_guid = str(uuid.uuid4())
    return get_internal_data_s3_path(file_guid)


def get_product_layer_container(product_layer_dataset_access: pd.Series) -> CloudPath:
    """
    Get internal or external product layer container
    """
    if product_layer_dataset_access['is_using_internal_vse_service']:
        # Connect to internal bucket
        product_layer_container = get_internal_product_layer_s3_path(product_layer_dataset_access['product_layer_dataset_path'])
    else:
        # Create client to external file system
        external_client = S3Client(
            aws_access_key_id=product_layer_dataset_access['external_access_key_id'],
            aws_secret_access_key=product_layer_dataset_access['external_secret'],
            endpoint_url=product_layer_dataset_access['external_file_endpoint']
        )

        # Connect to external bucket
        container_url = f's3://{product_layer_dataset_access['external_bucket_name']}/{product_layer_dataset_access['product_layer_dataset_path']}'
        product_layer_container = CloudPath(container_url, client=external_client)

    return product_layer_container


def get_product_layer_dataset_zip(product_layer_container: CloudPath) -> CloudPath:
    """
    Get product layer dataset zip from internal or external storage
    """
    # Get product layer dataset zip from the bucket
    zips = list(product_layer_container.glob('*.zip'))

    # Check a single zip has been found
    if not zips:
        raise ClmsVseException(f"No product layer dataset zip found in container: {product_layer_container.name}")
    elif len(zips) > 1:
        raise ClmsVseException(f"Multiple product layer dataset zips found in container: {product_layer_container.name}")

    return zips[0]


def check_validation_files_are_valid(validation_filepaths: list[CloudPath | Path], expected_columns: list[str]):
    """
    Check validation files exist, contain a single layer with expected columns
    """
    # Check validation files exist
    for validation_filepath in validation_filepaths:
        if not validation_filepath.is_file():
            raise ClmsVseException(f"Extracted validation file does not exist: {validation_filepath}")

    # Check files have only one layer
    for validation_filepath in validation_filepaths:
        num_layers = len(fiona.listlayers(str(validation_filepath)))
        if num_layers != 1:
            raise ClmsVseException(f"Validation file contains {num_layers} layers (expected 1): {validation_filepath}")

    # Check validation files contain the expected columns for analysis
    for validation_filepath in validation_filepaths:
        # Read validation file header only
        validation_gdf = gpd.read_file(validation_filepath, rows=0)

        # Check for any missing column
        missing_columns = []
        for col in expected_columns:
            if col not in validation_gdf.columns:
                missing_columns.append(col)

        if missing_columns:
            raise ClmsVseException(f"Extracted validation file is missing the following fields: {missing_columns}")
