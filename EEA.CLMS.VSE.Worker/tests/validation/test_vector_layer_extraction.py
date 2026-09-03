import os
from pathlib import Path
import shutil
import zipfile

import boto3
from cloudpathlib import implementation_registry, CloudPath
from cloudpathlib.local import LocalS3Client, local_s3_implementation
import geopandas as gpd
from moto import mock_aws
from shapely.geometry import Point, Polygon
import pandas as pd
import pytest

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.validation import vector_layer_extraction, utils
from clms_vse.validation.clms_vse_exception import ClmsVseException
from clms_vse.validation.vector_layer_extraction import (
    extract_single_point_values,
    extract_value_by_point_intersection,
    main,
    get_product_layer_vectors_in_zip,
    get_product_layer_vectors_in_container,
    intersect_validation_points_with_vector_layers
)
import clms_vse.validation.utils


@pytest.fixture
def local_vectors(data_folder):
    zip_path = os.path.join(data_folder, 'product_layer_multiple_vectors.zip')
    vectors = [
        f'/vsizip/{zip_path}/product_layer_vector_1.gpkg',
        f'/vsizip/{zip_path}/product_layer_vector_2.gpkg',
        f'/vsizip/{zip_path}/product_layer_vector_3.gpkg',
    ]
    return vectors


class TestMain:
    @staticmethod
    def mock_check_database_connection(*args):
        return True

    def test_extracts_point_value_from_vectors_in_zip_and_writes_extracted_validation_files_to_s3(self,
                                                                                                validation_filepath,
                                                                                                monkeypatch,
                                                                                                product_layer_dataset_zip,
                                                                                                internal_bucket_name,
                                                                                                internal_product_layer_bucket_name,
                                                                                                local_vectors):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': True,
                'years': '2018',
                'product_layer_dataset_path': '',
            })

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        def mock_get_job_validation_map_field_name(*args):
            return "code_2018"

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_map_field_name', mock_get_job_validation_map_field_name)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_vectors_in_zip(*args):
            return local_vectors

        monkeypatch.setattr(vector_layer_extraction, 'get_product_layer_vectors_in_zip', mock_get_product_layer_vectors_in_zip)

        with mock_aws():
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            boto3.client('s3').create_bucket(Bucket=internal_product_layer_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(internal_product_layer_bucket_name).upload_file(product_layer_dataset_zip, 'product_layer_vector.zip')

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_extracts_point_value_from_vectors_in_container_and_writes_extracted_validation_files_to_s3(
            self, validation_filepath, monkeypatch, internal_bucket_name, tmp_path, data_folder):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
                'years': '2018',
                'product_layer_version_and_revision': 'v03_r01'
            })

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        def mock_get_job_validation_map_field_name(*args):
            return "code_2018"

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_map_field_name', mock_get_job_validation_map_field_name)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)

        def mock_get_product_layer_container(*args):
            return tmp_path

        # NOTE: aws mock doesn't work with GDAL, so returning local container
        monkeypatch.setattr(utils, 'get_product_layer_container', mock_get_product_layer_container)

        # Unzip vectors into tmp folder
        with zipfile.ZipFile(os.path.join(data_folder, 'product_layer_multiple_vectors.zip')) as f:
            f.extractall(tmp_path)

        # Rename file to have the expected pattern
        for i in range(1, 4):
            vector = tmp_path / f'product_layer_vector_{i}.gpkg'
            vector.rename(str(vector).replace('.gpkg', f'CLMS_HRLSLF_SWF_S2018_VEC_E40N41_03035_V0{i}_R01.gpkg'))

        with mock_aws():
            # Create mock bucket
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_clms_vse_exception_if_no_vectors_found(self, validation_filepath, monkeypatch, internal_bucket_name,
                                                    tmp_path, data_folder):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
                'years': '2018',
                'product_layer_version_and_revision': 'v03r99'
            })

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)

        def mock_get_product_layer_container(*args):
            return tmp_path

        def mock_get_job_validation_map_field_name(*args):
            return "code_2018"

        monkeypatch.setattr(ClmsVseRepo,'get_job_validation_map_field_name',mock_get_job_validation_map_field_name)

        # NOTE: aws mock doesn't work with GDAL, so returning local container
        monkeypatch.setattr(utils, 'get_product_layer_container', mock_get_product_layer_container)

        # Unzip vectors into tmp folder
        with zipfile.ZipFile(os.path.join(data_folder, 'product_layer_multiple_vectors.zip')) as f:
            f.extractall(tmp_path)

        # Rename file to have the expected pattern
        for i in range(1, 4):
            vector = tmp_path / f'product_layer_vector_{i}.gpkg'
            vector.rename(str(vector).replace('.gpkg', f'CLMS_HRLSLF_SWF_S2018_VEC_E40N41_03035_V0{i}_R01.gpkg'))

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert "No vector files found to extract data from" in str(e.value)

    def test_accesses_vectors_from_external_bucket(self, validation_filepath, monkeypatch, product_layer_dataset_zip,
                                                   internal_bucket_name, local_vectors):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': False,
                'years': '2018',
                'product_layer_dataset_path': '',
                'external_access_key_id': 'test',
                'external_secret': 'test',
                'external_file_endpoint': 'https://s3.test.com',
                'external_bucket_name': 'external_bucket',
            })

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        def mock_get_product_layer_container(*args):
            return CloudPath(f's3://external_bucket/')

        def mock_get_job_validation_map_field_name(*args):
            return "code_2018"

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        monkeypatch.setattr(ClmsVseRepo,'get_job_validation_map_field_name', mock_get_job_validation_map_field_name)
        monkeypatch.setattr(ClmsVseRepo, 'insert_job_file', self.mock_check_database_connection)
        monkeypatch.setattr(clms_vse.validation.utils, 'get_product_layer_container', mock_get_product_layer_container)

        def mock_get_product_layer_vectors_in_zip(*args):
            return local_vectors

        # NOTE: aws mock doesn't work with GDAL, so returning local vector paths
        monkeypatch.setattr(vector_layer_extraction, 'get_product_layer_vectors_in_zip', mock_get_product_layer_vectors_in_zip)

        with mock_aws():
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            # TODO: find a way to mock buckets with different endpoints as even if the endpoint is specified here,
            #       moto doesn't make a difference when reading from the buckets
            boto3.client('s3', endpoint_url='https://s3.test.com').create_bucket(Bucket='external_bucket')
            s3 = boto3.resource('s3')
            s3.Bucket('external_bucket').upload_file(product_layer_dataset_zip, 'product_layer_vector.zip')

            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 0
            assert main(1, 2)
            assert len(list(CloudPath('s3://internal_bucket/').glob('*'))) == 2  # 2 uploaded files

    def test_clms_vse_exception_if_map_column_not_configured(self, monkeypatch):

        def mock_get_job_validation_map_field_name(*args):
            return None

        monkeypatch.setattr(
            ClmsVseRepo,
            'check_database_connection',
            self.mock_check_database_connection
        )

        monkeypatch.setattr(
            ClmsVseRepo,
            'get_job_validation_map_field_name',
            mock_get_job_validation_map_field_name
        )

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert str(e.value) == ("Cannot run vector extraction for job ID 1. "
                                "The validation dataset does not have a map column configured. "
                                "This must be set in the Validation Datasets page."
                                )


class TestGetProductLayerVectorsInZip:
    def test_returns_list_with_single_vector_in_zip(self, data_folder, tmp_path):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_vector.zip'))

        actual_list = get_product_layer_vectors_in_zip(product_layer_dataset_zip, tmp_path)

        expected_list = [f'{tmp_path / 'product_layer_vector.gpkg'}']

        assert actual_list == expected_list

    def test_returns_list_of_all_vectors_in_zip(self, data_folder, tmp_path):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_multiple_vectors.zip'))

        actual_list = get_product_layer_vectors_in_zip(product_layer_dataset_zip, tmp_path)

        expected_list = [
            f'{tmp_path / 'product_layer_vector_1.gpkg'}',
            f'{tmp_path / 'product_layer_vector_2.gpkg'}',
            f'{tmp_path / 'product_layer_vector_3.gpkg'}'
        ]

        assert actual_list == expected_list

    def test_returns_correct_list_of_vectors_for_s3_bucket_stored_zip(self, data_folder, monkeypatch, tmp_path):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_multiple_vectors.zip'))

        # Set s3 to use local implementation in cloudpathlib
        monkeypatch.setitem(implementation_registry, 's3', local_s3_implementation)

        # Create local temporary bucket
        local_pathlib_path = LocalS3Client.get_default_storage_dir() / 'cloudpathlib-test-bucket'
        local_pathlib_path.mkdir(exist_ok=True, parents=True)

        # Copy zip to local temporary bucket
        shutil.copy(product_layer_dataset_zip, local_pathlib_path)

        product_layer_dataset_zip_mock_s3 = CloudPath('s3://cloudpathlib-test-bucket/product_layer_multiple_vectors.zip')
        actual_list = get_product_layer_vectors_in_zip(product_layer_dataset_zip_mock_s3, tmp_path)

        expected_list = [
            f'{tmp_path / 'product_layer_vector_1.gpkg'}',
            f'{tmp_path / 'product_layer_vector_2.gpkg'}',
            f'{tmp_path / 'product_layer_vector_3.gpkg'}'
        ]

        assert actual_list == expected_list


class TestGetProductLayerVectorsInContainer:
    test_data = (
        ('2018', 'v01r14', [
            'product_s2018_tile1_v01r14.gpkg',
            'product_s2018_tile2_v01r14.gpkg',
            'product_s2018_tile3_v01r14.gpkg',
            'product_c2018_tile1_v01r14.gpkg',
        ]),
        ('2018', 'v02r14', [
            'product_s2018_tile1_v02r14.gpkg'
        ]),
        ('2018', 'v01r02', [
            'product_s2018_tile1_v01r02.gpkg'
        ]),
    )

    @pytest.mark.parametrize('years, version, expected', test_data)
    def test_returns_correct_list_of_vectors_for_local_folder(self, tmp_path, years, version, expected):
        # Create mock files
        files = [
            tmp_path / 'product_s2018_tile1_v01r14.gpkg',
            tmp_path / 'product_s2018_tile2_v01r14.gpkg',
            tmp_path / 'product_s2018_tile3_v01r14.gpkg',
            tmp_path / 'product_s2018_tile1_v02r14.gpkg',
            tmp_path / 'product_s2018_tile1_v01r02.gpkg',
            tmp_path / 'product_c2018_tile1_v01r14.gpkg',
            tmp_path / 'product_s2018_tile1_v01r141.gpkg',
            tmp_path / 'product_s2018_tile1_v01r14.txt',
        ]
        for file in files:
            file.touch()

        expected = [str(tmp_path / r) for r in expected]

        actual = get_product_layer_vectors_in_container(tmp_path, years, version)

        assert sorted(actual) == sorted(expected)

    @pytest.mark.parametrize('years, version, expected', test_data)
    def test_returns_correct_list_of_vectors_for_s3_container(self, years, version, expected, internal_bucket_name):
        expected = [f's3://{internal_bucket_name}/{r}' for r in expected]

        with mock_aws():
            # Create mock bucket and create mock files
            boto3.client('s3').create_bucket(Bucket=internal_bucket_name)
            files = [
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r14.gpkg',
                f's3://{internal_bucket_name}/product_s2018_tile2_v01r14.gpkg',
                f's3://{internal_bucket_name}/product_s2018_tile3_v01r14.gpkg',
                f's3://{internal_bucket_name}/product_s2018_tile1_v02r14.gpkg',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r02.gpkg',
                f's3://{internal_bucket_name}/product_c2018_tile1_v01r14.gpkg',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r141.gpkg',
                f's3://{internal_bucket_name}/product_s2018_tile1_v01r14.txt',
            ]
            for file in files:
                CloudPath(file).touch()

            actual = get_product_layer_vectors_in_container(CloudPath(f's3://{internal_bucket_name}'), years, version)

        assert sorted(actual) == sorted(expected)


class TestIntersectValidationPointsWithVectorLayers:
    @pytest.fixture
    def validation_file(self, data_folder):
        return os.path.join(data_folder, 'validation_for_SWF_vector.gpkg')

    def test_extract_values_from_single_vector_layer(self, data_folder, validation_file):
        product_layer_dataset_zip = Path(os.path.join(data_folder, 'product_layer_vector.zip')).as_posix()
        vector = f'zip://{product_layer_dataset_zip}!/product_layer_vector.gpkg'

        expected = [0, 0, 0, 1.0, 1.0, 1.0, 1.0]

        actual_gdf = intersect_validation_points_with_vector_layers(validation_file, [vector], 'code_2018')

        actual = actual_gdf[0]['Map'].tolist()

        assert actual == expected

    def test_raises_if_no_vector_layers_have_matching_crs_with_current_validation_layer(self, data_folder):
        validation_file = Path(data_folder) / 'validation_for_SWF_vector.gpkg'
        vector_zip = Path(data_folder, 'vector_dataset_does_not_match_validation_layer_crs.zip').as_posix()
        vector_path = f'zip://{vector_zip}!/vector_dataset_does_not_match_validation_layer_crs.gpkg'

        with pytest.raises(ClmsVseException, match=r"No vector files matched CRS .* for validation layer"):
            intersect_validation_points_with_vector_layers(validation_file, [vector_path], 'code_2018')

    def test_raises_if_validation_layer_missing_uid_field(self, data_folder):
        validation_file_missing_uid_field = Path(data_folder) / 'validation_missing_uid_field.gpkg'

        vector_zip = Path(data_folder, 'product_layer_vector.zip').as_posix()
        vector_path = f'zip://{vector_zip}!/product_layer_vector.gpkg'

        with pytest.raises(ClmsVseException, match="does not contain required UID field"):
            intersect_validation_points_with_vector_layers(validation_file_missing_uid_field, [vector_path],
                                                           'code_2018')


class TestExtractValueByPointIntersection:
    @pytest.fixture
    def validation_gdf(self):
        # One point inside and one outside the polygon
        return gpd.GeoDataFrame({
            'POINT_ID': [1, 2],
            'geometry': [Point(0.5, 0.5), Point(2, 2)]
        }, geometry='geometry', crs='EPSG:3035')

    @pytest.fixture
    def vector_gdf(self):
        return gpd.GeoDataFrame({
            'code_2018': [1],
            'geometry': [Polygon([(0, 0), (1, 0), (1, 1), (0, 1)])]
        }, geometry='geometry', crs='EPSG:3035')

    def test_intersection_values_correct(self, validation_gdf, vector_gdf):
        result = extract_value_by_point_intersection(vector_gdf, validation_gdf, 'code_2018')

        values = result.sort_values('POINT_ID')['code_2018'].tolist()
        # First point intersects, second one doesn't
        assert values[0] == 1
        assert pd.isna(values[1])

    def test_missing_field_to_extract_raises(self, validation_gdf):
        vector_gdf = gpd.GeoDataFrame({
            'geometry': [Polygon([(0, 0), (1, 0), (1, 1), (0, 1)])]
        }, geometry='geometry', crs='EPSG:3035')

        with pytest.raises(ClmsVseException, match=rf"Expected field 'code' not found"):
            extract_value_by_point_intersection(vector_gdf, validation_gdf, 'code')


class TestExtractSinglePointValues:
    def test_raises_on_conflicting_values(self):
        df = pd.DataFrame({
            'PointID': [1, 1],
            'code': [1.0, 2.0]
        })

        with pytest.raises(ClmsVseException, match="Conflicting values found for validation points:"):
            extract_single_point_values(df, uid_field='PointID', value_field='code')

    def test_returns_single_value_when_duplicates_identical(self):
        df = pd.DataFrame({
            'PointID': [2, 2],
            'value': [5.0, 5.0]
        })

        result = extract_single_point_values(df, uid_field='PointID', value_field='value')

        assert result == {2: 5.0}

    def test_extracts_single_value(self):
        df = pd.DataFrame({
            'PointID': [3, 4],
            'code': [1.0, 2.0]
        })

        result = extract_single_point_values(df, uid_field='PointID', value_field='code')

        assert result == {3: 1.0, 4: 2.0}

    def test_raises_if_value_field_missing(self):
        df = pd.DataFrame({
            'PointID': [1, 2]
        })

        with pytest.raises(ValueError, match="Expected value field 'code' not found in joined DataFrame"):
            extract_single_point_values(df, uid_field='PointID', value_field='code')
