import uuid

import boto3
from moto import mock_aws
import pandas as pd
import pytest
from cloudpathlib import CloudPath, implementation_registry
from cloudpathlib.local import LocalS3Client, local_s3_implementation

from clms_vse.validation.clms_vse_exception import ClmsVseException
import clms_vse.validation.utils
from clms_vse.validation.utils import (
    check_validation_files_are_valid,
    create_internal_data_s3_filepath,
    get_internal_data_s3_path,
    get_internal_product_layer_s3_path,
    get_product_layer_container,
    get_product_layer_dataset_zip
)


class TestGetInternalDataS3Path:
    test_data = (
        ('container/path', 's3://internal_bucket/container/path'),
        ('path/to/raster.tif', 's3://internal_bucket/path/to/raster.tif'),
        ('', 's3://internal_bucket/')
    )

    @pytest.mark.parametrize('key, expected', test_data)
    def test_returns_correct_internal_data_s3_path(self, key, expected):
        expected = CloudPath(expected)

        actual = get_internal_data_s3_path(key)

        assert actual == expected


class TestGetInternalProductLayerS3Path:
    test_data = (
        ('container/path', 's3://product_layer_bucket/container/path'),
        ('path/to/raster.tif', 's3://product_layer_bucket/path/to/raster.tif'),
        ('', 's3://product_layer_bucket/')
    )

    @pytest.mark.parametrize('key, expected', test_data)
    def test_returns_correct_internal_product_layer_s3_path(self, key, expected):
        expected = CloudPath(expected)

        actual = get_internal_product_layer_s3_path(key)

        assert actual == expected


class TestCreateInternalDataS3Filepath:
    def test_returns_correct_internal_data_s3_filepath(self, monkeypatch):
        def mock_uuid4():
            return '123-abc'

        monkeypatch.setattr(uuid, 'uuid4', mock_uuid4)

        expected = CloudPath('s3://internal_bucket/123-abc')

        actual = create_internal_data_s3_filepath()

        assert actual == expected


class TestGetProductLayerContainer:
    def test_returns_correct_internal_product_layer_container(self, local_bucket_name,
                                                              internal_product_layer_bucket_name):
        mock_dataset_access = pd.Series({
            'is_using_internal_vse_service': True,
            'product_layer_dataset_path': f'path/to/dataset/container'
        })

        expected = CloudPath(f's3://{internal_product_layer_bucket_name}/path/to/dataset/container')

        actual = get_product_layer_container(mock_dataset_access)

        assert actual == expected

    def test_returns_correct_external_product_layer_container(self, monkeypatch, local_bucket_name):
        monkeypatch.setitem(implementation_registry, 's3', local_s3_implementation)
        monkeypatch.setattr(clms_vse.validation.utils, 'S3Client', LocalS3Client)

        expected = CloudPath(f's3://test-bucket/path/to/dataset/container')

        mock_dataset_access = pd.Series({
            'is_using_internal_vse_service': False,
            'external_access_key_id': 'test',
            'external_secret': 'test',
            'external_file_endpoint': 's3.test.com',
            'external_bucket_name': local_bucket_name,
            'product_layer_dataset_path': 'path/to/dataset/container'
        })

        actual = get_product_layer_container(mock_dataset_access)

        assert actual == expected


class TestGetProductLayerDatasetZip:
    test_data = (
        ('', 's3://test-bucket/product_layer_raster.zip'),
        ('container/', 's3://test-bucket/container/product_layer_raster.zip'),
        ('another/container/', 's3://test-bucket/another/container/product_layer_raster.zip')
    )

    @pytest.mark.parametrize('container, expected_zip', test_data)
    def test_gets_zip_from_container(self, local_bucket_name, product_layer_dataset_zip, container, expected_zip):
        expected_zip = CloudPath(expected_zip)

        product_layer_container = CloudPath(f's3://{local_bucket_name}/{container}')

        with mock_aws():
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=local_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(local_bucket_name).upload_file(product_layer_dataset_zip, f'{container}product_layer_raster.zip')

            actual_zip = get_product_layer_dataset_zip(product_layer_container)

        assert actual_zip == expected_zip

    def test_raises_clms_vse_exception_if_no_zip_file_found(self, local_bucket_name):
        with mock_aws(), pytest.raises(ClmsVseException) as e:
            # Create mock s3 bucket
            boto3.client('s3').create_bucket(Bucket=local_bucket_name)

            empty_container = CloudPath(f's3://{local_bucket_name}/container')
            empty_container.mkdir()

            get_product_layer_dataset_zip(empty_container)

        assert f'No product layer dataset zip found in container: container' in str(e.value)

    def test_raises_clms_vse_exception_if_multiple_zip_files_found(self, local_bucket_name, product_layer_dataset_zip):
        with mock_aws(), pytest.raises(ClmsVseException) as e:
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=local_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(local_bucket_name).upload_file(product_layer_dataset_zip, 'container/test.zip')
            s3.Bucket(local_bucket_name).upload_file(product_layer_dataset_zip, 'container/another.zip')

            container = CloudPath(f's3://{local_bucket_name}/container')

            get_product_layer_dataset_zip(container)

        assert f'Multiple product layer dataset zips found in container: container' in str(e.value)


class TestCheckValidationFilesAreValid:
    def test_raises_clms_vse_exception_if_validation_file_does_not_exist(self, data_folder):
        validation_filepath = data_folder / 'not_a_file.gpkg'

        with pytest.raises(ClmsVseException) as e:
            check_validation_files_are_valid([validation_filepath] * 2, [])

        assert 'Extracted validation file does not exist:' in str(e.value)

    def test_raises_clms_vse_exception_if_validation_file_has_more_than_one_layer(self, data_folder):
        validation_filepath = data_folder / 'multiple_layers.gpkg'

        with pytest.raises(ClmsVseException) as e:
            check_validation_files_are_valid([validation_filepath] * 2, [])

        assert 'Validation file contains 2 layers (expected 1): ' in str(e.value)

    def test_raises_clms_vse_exception_if_validation_file_does_not_have_all_expected_columns(self, validation_filepath):
        with pytest.raises(ClmsVseException) as e:
            check_validation_files_are_valid([validation_filepath] * 2, ['CLC18_Val', 'Map', 'Weight'])

        assert "Extracted validation file is missing the following fields: ['Map', 'Weight']" in str(e.value)
