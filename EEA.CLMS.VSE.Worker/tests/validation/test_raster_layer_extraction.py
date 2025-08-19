import os
from pathlib import Path
import shutil
import zipfile

import boto3
from cloudpathlib import implementation_registry, CloudPath
from cloudpathlib.local import LocalS3Client, local_s3_implementation
import geopandas
from moto import mock_aws
import numpy.ma
from osgeo import gdal
import pandas as pd
from pandas.testing import assert_series_equal
import pytest
from rasterio import RasterioIOError

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.validation import raster_layer_extraction, utils
from clms_vse.validation.clms_vse_exception import ClmsVseException
from clms_vse.validation.raster_layer_extraction import (
    main,
    mean_excluding_invalid,
    get_product_layer_rasters_in_zip,
    get_product_layer_rasters_in_container,
    group_rasters_by_projection,
    create_vrt_per_projection,
    extract_value_at_points,
    extract_mean_value_in_polygons
)
import clms_vse.validation.utils


@pytest.fixture
def local_rasters(data_folder):
    zip = os.path.join(data_folder, 'product_layer_multiple_rasters.zip')
    rasters = [
        f'/vsizip/{zip}/product_layer_raster_1.tif',
        f'/vsizip/{zip}/product_layer_raster_2.tif',
        f'/vsizip/{zip}/product_layer_raster_3.tif',
        f'/vsizip/{zip}/product_layer_raster_4.tif',
    ]
    return rasters


@pytest.fixture
def raster_vrt(tmp_path, local_rasters):
    raster_vrt = os.path.join(tmp_path, 'tmp_vrt.vrt')
    vrt = gdal.BuildVRT(raster_vrt, local_rasters)
    vrt = None  # Flush

    return raster_vrt


@pytest.fixture
def product_layer_raster_folder(data_folder):
    return data_folder / 'product_layer_raster'


class TestMain:
    @staticmethod
    def mock_check_database_connection(*args):
        return True

    def test_extracts_point_value_from_rasters_in_zip_and_writes_extracted_validation_files_to_s3(self,
                                                                                                  validation_filepath,
                                                                                                  monkeypatch,
                                                                                                  product_layer_dataset_zip,
                                                                                                  internal_bucket_name,
                                                                                                  internal_product_layer_bucket_name,
                                                                                                  local_rasters):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.CategoricalRaster

        def mock_get_job_product_layer_name(*args):
            return 'Forest Type (FTY)'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_name', mock_get_job_product_layer_name)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_rasters_in_zip(*args):
            return local_rasters

        # NOTE: aws mock doesn't work with GDAL, so returning local raster paths
        monkeypatch.setattr(raster_layer_extraction, 'get_product_layer_rasters_in_zip', mock_get_product_layer_rasters_in_zip)

        with mock_aws():
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            boto3.client('s3').create_bucket(Bucket=internal_product_layer_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(internal_product_layer_bucket_name).upload_file(product_layer_dataset_zip, 'product_layer_raster.zip')

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_extracts_point_value_from_rasters_in_container_and_writes_extracted_validation_files_to_s3(
            self, validation_filepath, monkeypatch, internal_bucket_name, tmp_path, data_folder):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
                'years': '2018',
                'product_layer_version_and_revision': 'v03r11'
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.CategoricalRaster

        def mock_get_job_product_layer_name(*args):
            return 'Forest Type (FTY)'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_name', mock_get_job_product_layer_name)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_container(*args):
            return tmp_path

        # NOTE: aws mock doesn't work with GDAL, so returning local container
        monkeypatch.setattr(utils, 'get_product_layer_container', mock_get_product_layer_container)

        # Unzip rasters into tmp folder
        with zipfile.ZipFile(os.path.join(data_folder, 'product_layer_multiple_rasters.zip')) as f:
            f.extractall(tmp_path)

        # Rename file to have the expected pattern
        for i in range(1, 5):
            raster = tmp_path / f'product_layer_raster_{i}.tif'
            raster.rename(str(raster).replace('.tif', f'_s2018_tile{i}_v03r11.tif'))

        with mock_aws():
            # Create mock bucket
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_extracts_point_value_from_layers_with_different_projections(self, validation_multiple_layers_filepath,
                                                                         monkeypatch, internal_bucket_name, tmp_path,
                                                                         data_folder):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': 'product_raster_layer',
                'years': '2018',
                'product_layer_version_and_revision': 'v01_r01'
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.CategoricalRaster

        def mock_get_job_product_layer_name(*args):
            return 'Forest Type (FTY)'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_multiple_layers_filepath,
                FileType.PlausibilityValidation: validation_multiple_layers_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_name', mock_get_job_product_layer_name)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_container(*args):
            return data_folder / 'product_layer_raster'

        # NOTE: aws mock doesn't work with GDAL, so returning local container
        monkeypatch.setattr(utils, 'get_product_layer_container', mock_get_product_layer_container)

        with mock_aws():
            # Create mock bucket
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_extracts_polygon_mean_from_rasters_in_zip_and_writes_extracted_validation_files_to_s3(self,
                                                                                                   monkeypatch,
                                                                                                   validation_polygons_filepath,
                                                                                                   product_layer_dataset_zip,
                                                                                                   internal_bucket_name,
                                                                                                   internal_product_layer_bucket_name,
                                                                                                   local_rasters):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.ContinuousRaster

        def mock_get_job_product_layer_name(*args):
            return 'Forest Type (FTY)'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_polygons_filepath,
                FileType.PlausibilityValidation: validation_polygons_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_name', mock_get_job_product_layer_name)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_rasters_in_zip(*args):
            return local_rasters

        # NOTE: aws mock doesn't work with GDAL, so returning local raster paths
        monkeypatch.setattr(raster_layer_extraction, 'get_product_layer_rasters_in_zip', mock_get_product_layer_rasters_in_zip)

        with mock_aws():
            # Create mock buckets and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            boto3.client('s3').create_bucket(Bucket=internal_product_layer_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(internal_product_layer_bucket_name).upload_file(product_layer_dataset_zip, 'product_layer_raster.zip')

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_clms_vse_exception_if_no_rasters_found(self, validation_filepath, monkeypatch, internal_bucket_name,
                                                    tmp_path, data_folder):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
                'years': '2020',
                'product_layer_version_and_revision': 'v03r11'
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.CategoricalRaster

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_container(*args):
            return tmp_path

        # NOTE: aws mock doesn't work with GDAL, so returning local container
        monkeypatch.setattr(utils, 'get_product_layer_container', mock_get_product_layer_container)

        # Unzip rasters into tmp folder
        with zipfile.ZipFile(os.path.join(data_folder, 'product_layer_multiple_rasters.zip')) as f:
            f.extractall(tmp_path)

        # Rename file to have the expected pattern
        for i in range(1, 5):
            raster = tmp_path / f'product_layer_raster_{i}.tif'
            raster.rename(str(raster).replace('.tif', f'_s2018_tile{i}_v03r11.tif'))

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert "No rasters found to extract data from" in str(e.value)

    def test_raises_clms_vse_exception_if_excluded_values_not_defined_for_product_layer(
            self, validation_filepath, monkeypatch, internal_bucket_name, tmp_path, data_folder):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
                'years': '2018',
                'product_layer_version_and_revision': 'v03r11'
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.CategoricalRaster

        def mock_get_job_product_layer_name(*args):
            return 'N2K Status'

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_name', mock_get_job_product_layer_name)

        def mock_get_product_layer_container(*args):
            return tmp_path

        # NOTE: aws mock doesn't work with GDAL, so returning local container
        monkeypatch.setattr(utils, 'get_product_layer_container', mock_get_product_layer_container)

        # Unzip rasters into tmp folder
        with zipfile.ZipFile(os.path.join(data_folder, 'product_layer_multiple_rasters.zip')) as f:
            f.extractall(tmp_path)

        # Rename file to have the expected pattern
        for i in range(1, 5):
            raster = tmp_path / f'product_layer_raster_{i}.tif'
            raster.rename(str(raster).replace('.tif', f'_s2018_tile{i}_v03r11.tif'))

        with mock_aws(), pytest.raises(ClmsVseException) as e:
            # Create mock bucket
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)

            assert main(1, 2)

        assert 'Excluded values not defined for product layer: N2K Status' in str(e.value)

    def test_accesses_rasters_from_external_bucket(self, validation_filepath, monkeypatch, product_layer_dataset_zip,
                                                   internal_bucket_name, local_rasters):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': False,
                'product_layer_dataset_path': '',
                'external_access_key_id': 'test',
                'external_secret': 'test',
                'external_file_endpoint': 'https://s3.test.com',
                'external_bucket_name': 'external_bucket',
            })

        def mock_get_job_product_layer_type(*args):
            return ProductLayerType.CategoricalRaster

        def mock_get_job_product_layer_name(*args):
            return 'Forest Type (FTY)'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        def mock_get_product_layer_container(*args):
            return CloudPath(f's3://external_bucket/')

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_type', mock_get_job_product_layer_type)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_name', mock_get_job_product_layer_name)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)
        monkeypatch.setattr(clms_vse.validation.utils, 'get_product_layer_container', mock_get_product_layer_container)

        def mock_get_product_layer_rasters_in_zip(*args):
            return local_rasters

        # NOTE: aws mock doesn't work with GDAL, so returning local raster paths
        monkeypatch.setattr(raster_layer_extraction, 'get_product_layer_rasters_in_zip', mock_get_product_layer_rasters_in_zip)

        with mock_aws():
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            # TODO: find a way to mock buckets with different endpoints as even if the endpoint is specified here,
            #       moto doesn't make a difference when reading from the buckets
            boto3.client('s3', endpoint_url='https://s3.test.com').create_bucket(Bucket='external_bucket')
            s3 = boto3.resource('s3')
            s3.Bucket('external_bucket').upload_file(product_layer_dataset_zip, 'product_layer_raster.zip')

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files


class TestGetProductLayerRastersInZip:
    def test_returns_list_with_single_raster_in_zip(self, data_folder, tmp_path):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_raster.zip'))

        actual_list = get_product_layer_rasters_in_zip(product_layer_dataset_zip, tmp_path)

        expected_list = [f'{tmp_path / 'product_layer_raster.tif'}']

        assert actual_list == expected_list

    def test_returns_list_of_all_rasters_in_zip(self, data_folder, tmp_path):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_multiple_rasters.zip'))

        actual_list = get_product_layer_rasters_in_zip(product_layer_dataset_zip, tmp_path)

        expected_list = [
            f'{tmp_path / 'product_layer_raster_1.tif'}',
            f'{tmp_path / 'product_layer_raster_2.tif'}',
            f'{tmp_path / 'product_layer_raster_3.tif'}',
            f'{tmp_path / 'product_layer_raster_4.tif'}'
        ]

        assert actual_list == expected_list

    def test_returns_correct_list_of_rasters_for_s3_bucket_stored_zip(self, data_folder, monkeypatch, tmp_path):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_multiple_rasters.zip'))

        # Set s3 to use local implementation in cloudpathlib
        monkeypatch.setitem(implementation_registry, 's3', local_s3_implementation)

        # Create local temporary bucket
        local_pathlib_path = LocalS3Client.get_default_storage_dir() / 'cloudpathlib-test-bucket'
        local_pathlib_path.mkdir(exist_ok=True, parents=True)

        # Copy zip to local temporary bucket
        shutil.copy(product_layer_dataset_zip, local_pathlib_path)

        product_layer_dataset_zip_mock_s3 = CloudPath('s3://cloudpathlib-test-bucket/product_layer_multiple_rasters.zip')
        actual_list = get_product_layer_rasters_in_zip(product_layer_dataset_zip_mock_s3, tmp_path)

        expected_list = [
            f'{tmp_path / 'product_layer_raster_1.tif'}',
            f'{tmp_path / 'product_layer_raster_2.tif'}',
            f'{tmp_path / 'product_layer_raster_3.tif'}',
            f'{tmp_path / 'product_layer_raster_4.tif'}'
        ]

        assert actual_list == expected_list


class TestGetProductLayerRastersInContainer:
    test_data = (
        ('2018', 'v01r14', [
            'product_s2018_tile1_v01r14.tif',
            'product_s2018_tile2_v01r14.tif',
            'product_s2018_tile3_v01r14.tif',
        ]),
        ('2018', 'v02r14', [
            'product_s2018_tile1_v02r14.tif'
        ]),
        ('2018', 'v01r02', [
            'product_s2018_tile1_v01r02.tif'
        ]),
        ('2021', 'v01r14', [
            'product_s2021_tile1_v01r14.tif'
        ]),
        ('2018-2021', 'v01r14', [
            'product_c2018-2021_tile1_v01r14.tif'
        ]),
    )

    @pytest.mark.parametrize('years, version, expected', test_data)
    def test_returns_correct_list_of_rasters_for_local_folder(self, tmp_path, years, version, expected):
        # Create mock files
        files = [
            tmp_path / 'product_s2018_tile1_v01r14.tif',
            tmp_path / 'product_s2018_tile2_v01r14.tif',
            tmp_path / 'product_s2018_tile3_v01r14.tif',
            tmp_path / 'product_s2018_tile1_v02r14.tif',
            tmp_path / 'product_s2018_tile1_v01r02.tif',
            tmp_path / 'product_s2021_tile1_v01r14.tif',
            tmp_path / 'product_s2018_tile1_v01r14.tif',
            tmp_path / 'product_c2018-2021_tile1_v01r14.tif',
            tmp_path / 'product_s2018_tile1_v01r141.tif',
            tmp_path / 'product_s2018_tile1_v01r14.txt',
        ]
        for file in files:
            file.touch()

        expected = [str(tmp_path / r) for r in expected]

        actual = get_product_layer_rasters_in_container(tmp_path, years, version)

        assert sorted(actual) == sorted(expected)

    @pytest.mark.parametrize('years, version, expected', test_data)
    def test_returns_correct_list_of_rasters_for_s3_container(self, years, version, expected, internal_bucket_name):
        expected = [f'/vsis3/{internal_bucket_name}/{r}' for r in expected]

        with mock_aws():
            # Create mock bucket and create mock files
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            files = [
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r14.tif',
                f's3://{internal_bucket_name}/product_s2018_tile2_v01r14.tif',
                f's3://{internal_bucket_name}/product_s2018_tile3_v01r14.tif',
                f's3://{internal_bucket_name}/product_s2018_tile1_v02r14.tif',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r02.tif',
                f's3://{internal_bucket_name}/product_s2021_tile1_v01r14.tif',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r14.tif',
                f's3://{internal_bucket_name}/product_c2018-2021_tile1_v01r14.tif',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r141.tif',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r14.txt',
            ]
            for file in files:
                CloudPath(file).touch()

            actual = get_product_layer_rasters_in_container(CloudPath(f's3://{internal_bucket_name}'), years, version)

        assert sorted(actual) == sorted(expected)


class TestGroupRastersByProjection:
    def test_groups_rasters_by_projection(self, product_layer_raster_folder):
        rasters = [
            os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_E34N17_03035_v01_r01.tif'),
            os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_gp_32620_v01_r01.tif'),
            os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_mq_32620_v01_r01.tif')
        ]

        expected = {
            'ETRS89-extended / LAEA Europe': [
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_E34N17_03035_v01_r01.tif')
            ],
            'WGS 84 / UTM zone 20N': [
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_gp_32620_v01_r01.tif'),
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_mq_32620_v01_r01.tif')
            ]
        }

        actual = group_rasters_by_projection(rasters, True)

        assert actual == expected

    def test_raises_clmsvse_exception_rasterio_io_error_when_external(self, monkeypatch):
        rasters = ["s3://bucket/raster.tif"]

        def mock_rasterio_open(*args, **kwargs):
            raise RasterioIOError("HTTP response code: 302")

        monkeypatch.setattr("rasterio.open", mock_rasterio_open)

        with pytest.raises(ClmsVseException) as exc_info:
            group_rasters_by_projection(rasters, is_using_internal_vse_service=False)

        assert "Error opening raster" in str(exc_info.value)
        assert "302" in str(exc_info.value)


class TestCreateVrtPerProjection:
    def test_creates_a_dictionary_of_vrt_per_projection(self, product_layer_raster_folder, tmp_path):
        rasters_per_projection = {
            'ETRS89-extended / LAEA Europe': [
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_E34N17_03035_v01_r01.tif')
            ],
            'WGS 84 / UTM zone 20N': [
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_gp_32620_v01_r01.tif'),
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_mq_32620_v01_r01.tif')
            ]
        }

        expected = {
            'ETRS89-extended / LAEA Europe': os.path.join(tmp_path, 'tmp_vrt_0.vrt'),
            'WGS 84 / UTM zone 20N': os.path.join(tmp_path, 'tmp_vrt_1.vrt')
        }

        actual = create_vrt_per_projection(rasters_per_projection, tmp_path)

        assert actual == expected

    def test_generates_correct_vrt_per_projection(self, product_layer_raster_folder, data_folder, tmp_path):
        tif_path_3035 = os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_E34N17_03035_v01_r01.tif')
        first_tif_path_32620 = os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_gp_32620_v01_r01.tif')
        second_tif_path_32620 = os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_mq_32620_v01_r01.tif')

        rasters_per_projection = {
            'ETRS89-extended / LAEA Europe': [tif_path_3035],
            'WGS 84 / UTM zone 20N': [first_tif_path_32620, second_tif_path_32620]
        }

        # Copy expected to tmp folder and replace tif path in VRTs as path is depending on the system
        expected_folder = tmp_path / 'expected'
        expected_folder.mkdir()

        test_vrt = os.path.join(data_folder, 'tmp_vrt_3035.vrt')
        tmp_vrt = os.path.join(expected_folder, 'tmp_vrt_0.vrt')
        with open(test_vrt) as src, open(tmp_vrt, 'w') as dst:
            vrt_data = src.read()
            vrt_data = vrt_data.format(tif_path_3035=tif_path_3035)
            dst.write(vrt_data)

        test_vrt = os.path.join(data_folder, 'tmp_vrt_32620.vrt')
        tmp_vrt = os.path.join(expected_folder, 'tmp_vrt_1.vrt')
        with open(test_vrt) as src, open(tmp_vrt, 'w') as dst:
            vrt_data = src.read()
            vrt_data = vrt_data.format(first_tif_path_32620=first_tif_path_32620,
                                       second_tif_path_32620=second_tif_path_32620)
            dst.write(vrt_data)

        expected = {
            'ETRS89-extended / LAEA Europe': os.path.join(expected_folder, 'tmp_vrt_0.vrt'),
            'WGS 84 / UTM zone 20N': os.path.join(expected_folder, 'tmp_vrt_1.vrt')
        }

        actual_folder = tmp_path / 'actual'
        actual_folder.mkdir()
        actual = create_vrt_per_projection(rasters_per_projection, actual_folder)

        for projection, actual_vrt in actual.items():
            with open(actual_vrt) as actual_file, open(expected[projection]) as expected_file:
                assert actual_file.read() == expected_file.read()

    def test_raises_error_if_rasters_have_different_projection(self, product_layer_raster_folder, tmp_path):
        # NOTE: asserts GDAL warnings are turned into errors and raised, otherwise it would silently fail in case of
        #       multiple projections
        rasters_per_projection = {
            'ETRS89-extended / LAEA Europe': [
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_E34N17_03035_v01_r01.tif'),
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_gp_32620_v01_r01.tif'),
                os.path.join(product_layer_raster_folder, 'product_layer_raster_s2018_R10m_mq_32620_v01_r01.tif')
            ]
        }

        with pytest.raises(RuntimeError) as e:
            create_vrt_per_projection(rasters_per_projection, tmp_path)

        assert 'gdalbuildvrt does not support heterogeneous projection: ' in str(e.value)


class TestExtractValueAtPoints:
    @pytest.fixture
    def validation_file(self, data_folder):
        return os.path.join(data_folder, 'validation.gpkg')

    def test_all_values_get_extracted_from_raster(self, data_folder, validation_file):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_raster.zip')).as_posix()
        raster = f'zip://{product_layer_dataset_zip}!/product_layer_raster.tif'

        validation_gdf = geopandas.read_file(validation_file)

        expected = [1, 6, 6, 3, 6, 7, 3, 2, 3, 1, 1, 7, 7, 7, 7, 7, 7, 3, 3, 3, 3, 6]

        actual = extract_value_at_points(raster, validation_gdf)

        assert actual == expected

    def test_extracts_value_from_raster_vrt_built_from_rasters_in_zip(self, raster_vrt, validation_file):
        validation_gdf = geopandas.read_file(validation_file)

        actual = extract_value_at_points(raster_vrt, validation_gdf)

        expected = [1, 6, 6, 3, 6, 7, 3, 2, 3, 1, 1, 7, 7, 7, 7, 7, 7, 3, 3, 3, 3, 6]

        assert actual == expected


class TestExtractMeanValueInPolygons:
    def test_extracts_correct_value_from_raster(self, raster_vrt, validation_polygons_filepath):
        validation_gdf = geopandas.read_file(validation_polygons_filepath)

        actual_series = extract_mean_value_in_polygons(raster_vrt, validation_gdf, [254, 255])

        expected_series = pd.Series([2.3125, 6.0, 5.8125, 2.5, 4.3125, 7.0, 5.0, 2.0, 3.0, 1.3125, 1.3125,
                                     7.0, 7.0, 7.0, 7.0, 7.0, 6.5625, 3.0, 3.0, 3.0, 3.75, 5.6875],
                                    name='mean_excluding_invalid')

        assert_series_equal(actual_series, expected_series)

    def test_raises_clms_vse_exception_if_selecting_more_than_16_values(self, raster_vrt, validation_polygons_filepath):
        validation_gdf = geopandas.read_file(validation_polygons_filepath).buffer(2)

        with pytest.raises(ClmsVseException) as e:
            extract_mean_value_in_polygons(raster_vrt, validation_gdf, [254, 255])

        assert 'Too many values selected: 24' in str(e.value)


class TestMeanExcludingInvalidValues:
    test_data_no_invalid = (
        (numpy.ma.masked_array([1, 2, 3, 4, 5, 6, 7, 8], mask=[0, 0, 0, 0, 0, 0, 0, 0]), 4.5),
        (numpy.ma.masked_array([[1, 2], [3, 4], [5, 6], [7, 8], [9, 10]],
                               mask=[[1, 0], [0, 0], [0, 0], [0, 0], [0, 1]]), 5.5),
        (numpy.ma.masked_array([[1, 1, 1, 1], [2, 3, 4, 5], [7, 8, 9, 14], [2, 0, 50, 31]],
                               mask=[[0, 0, 0, 1], [1, 1, 0, 0], [1, 0, 0, 0], [0, 0, 0, 0]]), 10.5)
    )

    @pytest.mark.parametrize('array, expected', test_data_no_invalid)
    def test_returns_correct_mean_value_when_no_values_to_exclude(self, array, expected):
        actual = mean_excluding_invalid(array, [], 8)

        assert actual == expected

    test_data_invalid_values = (
        ([1], 3.1),
        ([4], 1.9),
        ([2, 3], 2.5)
    )

    @pytest.mark.parametrize('invalid_values, expected', test_data_invalid_values)
    def test_returns_correct_mean_value_when_values_to_exclude(self, invalid_values, expected):
        array = numpy.ma.masked_array([[1, 2, 3, 4], [1, 2, 3, 4], [1, 2, 3, 4], [1, 2, 3, 4]],
                                      mask=[[0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 0], [0, 0, 0, 0]])

        actual = mean_excluding_invalid(array, invalid_values, 8)

        assert actual == expected

    test_data_valid_below_threshold = (
        [1, 4],
        [1, 2, 3],
        [3, 4]
    )

    @pytest.mark.parametrize('invalid_values', test_data_valid_below_threshold)
    def test_returns_nan_when_number_of_valid_values_below_threshold(self, invalid_values):
        array = numpy.ma.masked_array([[1, 2, 3, 4], [1, 2, 3, 4], [1, 2, 3, 4], [1, 2, 3, 4]],
                                      mask=[[0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 0], [0, 0, 0, 0]])

        actual = mean_excluding_invalid(array, invalid_values, 8)

        assert numpy.isnan(actual)
