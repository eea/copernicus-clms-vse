import os
from pathlib import Path

import pytest

# Mock environment variables setup in docker
os.environ['BROKER_CONNECTION_STRING'] = 'amqp://'
os.environ['CELERY_QUEUE_NAME'] = 'test'
os.environ['CLMS_VSE_WORKER_VERSIONS_DIR'] = ''
os.environ['POSTGRES_DB'] = 'test'
os.environ['POSTGRES_USER'] = 'test'
os.environ['POSTGRES_PASSWORD'] = 'test'
os.environ['PGHOST'] = 'test'
os.environ['PGPORT'] = '5432'
os.environ['INTERNAL_DATA_S3_BUCKET'] = 'internal_bucket'
os.environ['INTERNAL_PRODUCT_LAYER_S3_BUCKET'] = 'product_layer_bucket'
os.environ['MOTO_S3_CUSTOM_ENDPOINTS'] = 'https://s3.test.com'


@pytest.fixture(autouse=True)
def aws_credentials():
    os.environ['AWS_ACCESS_KEY_ID'] = 'test'
    os.environ['AWS_SECRET_ACCESS_KEY'] = 'test'
    os.environ['AWS_DEFAULT_REGION'] = 'us-east-1'  # https://stackoverflow.com/a/49665620/3628232


@pytest.fixture
def data_folder():
    top_dir = os.path.dirname(os.path.dirname(__file__))
    return Path(top_dir) / 'test_data'


@pytest.fixture
def boundary_filepath(data_folder):
    return data_folder / 'boundary.gpkg'


@pytest.fixture
def validation_filepath(data_folder):
    return data_folder / 'validation.gpkg'


@pytest.fixture
def validation_polygons_filepath(data_folder):
    return data_folder / 'validation_polygons.gpkg'


@pytest.fixture
def validation_out_of_boundary_filepath(data_folder):
    return data_folder / 'validation_not_within_boundary.gpkg'


@pytest.fixture
def validation_multiple_layers_filepath(data_folder):
    return data_folder / 'validation_multiple_layers.gpkg'


@pytest.fixture
def product_layer_dataset_zip(data_folder):
    return data_folder / 'product_layer_raster.zip'


@pytest.fixture
def local_bucket_name():
    return 'test-bucket'


@pytest.fixture
def internal_bucket_name():
    return 'internal_bucket'


@pytest.fixture
def internal_product_layer_bucket_name():
    return 'product_layer_bucket'


@pytest.fixture
def validation_filepath_gramd(data_folder):
    return data_folder / 'validation_gramd.gpkg'


@pytest.fixture
def extracted_validation_filepath_categorical(data_folder):
    return data_folder / 'extracted_validation_categorical.gpkg'


@pytest.fixture
def extracted_validation_filepath_continuous(data_folder):
    return data_folder / 'extracted_validation_continuous.gpkg'


@pytest.fixture
def extracted_report_style_template_filepath(data_folder):
    return data_folder / 'report_style_template.dotx'
