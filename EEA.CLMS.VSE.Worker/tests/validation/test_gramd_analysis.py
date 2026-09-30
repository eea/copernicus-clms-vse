from collections import Counter
from pathlib import Path

import geopandas
import pandas as pd
from pandas.testing import assert_frame_equal
import pytest
from shapely import Point

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.estimator_method import EstimatorMethod
from clms_vse.repo.file_type import FileType
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.validation.confusion_matrix_type import ConfusionMatrixType
from clms_vse.validation.gramd_analysis import (
    main,
    process_gramd,
    create_gramd_confusion_matrix,
    create_gramd_agreement_table
)
from clms_vse.validation import utils
from clms_vse.validation.validation_scenario import ValidationScenario


@pytest.fixture
def validation_gdf_gramd():
    return geopandas.GeoDataFrame({
        'GRAME2023_Map': [4] * 3 + [3] * 5 + [2] * 2 + [1] * 3 + [0] * 7,
        'GRAME23_Val': [4] * 1 + [0] * 2 + [3] * 3 + [2] * 3 + [0] * 3 + [1] * 4 + [0] * 2 + [253] * 2,
        'GRAMD23_1_Val': [1] * 2 + [0] * 2 + [1] * 11 + [0] * 3 + [65533] * 2,
        'GRAMD23_2_Val': [1] * 10 + [0] * 8 + [65533] * 2,
        'GRAMD23_3_Val': [1] * 6 + [0] * 12 + [65533] * 2,
        'GRAMD23_4_Val': [1] * 4 + [0] * 14 + [65533] * 2,
        'GRAMD23_Val_Count': [4] * 2 + [3] * 4 + [2] * 4 + [1] * 5 + [0] * 3 + [253] * 2,
        'BGR': ['BGR'] * 20,
        'VA_ID': ['VA'] * 20,
        'geometry': [Point(1, 1)] * 20
    })


@pytest.fixture
def gramd_confusion_matrix_df():
    gramd_confusion_matrix_df = pd.DataFrame({
        0: [3, 0, 0, 0, 0, 3],
        1: [2, 3, 0, 0, 0, 5],
        2: [0, 0, 2, 2, 0, 4],
        3: [0, 0, 0, 3, 1, 4],
        4: [0, 0, 0, 0, 2, 2],
        '253: no grassland': [2, 0, 0, 0, 0, 2],
        'Total': [7, 3, 2, 5, 3, 20]
    }, index=pd.Series([0, 1, 2, 3, 4, 'Total'], name='Mowing events'))
    gramd_confusion_matrix_df = gramd_confusion_matrix_df.astype('Int64')
    return gramd_confusion_matrix_df


@pytest.fixture
def gramd_agreement_table_df():
    gramd_agreement_table_df = pd.DataFrame({
        'Total mowing dates': [3, 4, 15, 12, 34],
        'Mowing dates confirmed': [3, 4, 13, 11, 31],
        'Agreement [%]': [1, 1, 0.86666, 0.91666, 0.91176]
    }, index=pd.Series([1, 2, 3, 4, 'Total'], name='Mowing events'))
    return gramd_agreement_table_df


class TestMain:
    test_data_gramd_confusion_matrix = [
        ('EEA38', 3, 2, ('EEA38',)),
        ('BGR', 7, 4, ('ALP', 'ATL', 'CON')),
        ('VA', 9, 5, ('BA', 'DEB1', 'FRG0', 'FRG1'))
    ]

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups', test_data_gramd_confusion_matrix)
    def test_creates_output_files_for_gramd_confusion_matrix(self, monkeypatch, mocker, validation_filepath_gramd,
                                                             extracted_report_style_template_filepath, tmp_path,
                                                             estimator_method, scenario, expected_step_count,
                                                             expected_file_count, groups):
        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath_gramd
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='GRAME23_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Grassland Mowing Dates (GRAMD)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.GRAMD)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_dataset_access_details',
                            return_value=pd.Series({
                                                   'is_using_internal_vse_service': True,
                                                   'is_product_layer_data_compressed': False,
                                                   'product_layer_dataset_path': 'product_layer_vector/',
                                                   'product_layer_version_and_revision': 'v01_r01',
                                                   'years': '2023',
                                                   'external_file_endpoint': '',
                                                   'external_bucket_name': '',
                                                   'external_access_key_id': '',
                                                   'external_secret': '',
                                                })
                            )
        mock_insert_step_file = mocker.patch.object(ClmsVseRepo, 'insert_step_file')
        mock_insert_step_activity = mocker.patch.object(ClmsVseRepo, 'insert_step_activity')
        mocker.patch.object(ClmsVseRepo, 'get_job_aggregated_categories', return_value=[])

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.GRAMDCount.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_GRAMDCount.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_GRAMDCount.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_GRAMDCount.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count-1} CSV, '
                                                          f'{expected_file_count-1} PNG, 1 DOCX')


class TestProcessGramd:
    def test_generates_files_for_gramd_confusion_matrix(self, mocker, monkeypatch, tmp_path, validation_gdf_gramd,
                                                        gramd_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        mowing_instance_columns = [f"GRAMD23_{i}_Val" for i in range(1, 5)]
        actual = process_gramd(
            clms_vse_repo=clms_vse_repo, job_id=1, step_id=1, validation_type='Blind',
            scenario=ValidationScenario.EEA38, confusion_matrix_type=ConfusionMatrixType.GRAMDCount,
            map_column="GRAME2023_Map", val_column=f"GRAMD23_Val_Count", num_mowing_instances=4,
            mowing_instance_columns=mowing_instance_columns, validation_gdf=validation_gdf_gramd, group_name=None,
            product_layer_name='Test', files_created_num=Counter()
        )
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, gramd_confusion_matrix_df)

    def test_generates_files_for_gramd_agreement_table(self, mocker, monkeypatch, tmp_path, validation_gdf_gramd,
                                                       gramd_agreement_table_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        mowing_instance_columns = [f"GRAMD23_{i}_Val" for i in range(1, 5)]
        actual = process_gramd(
            clms_vse_repo=clms_vse_repo, job_id=1, step_id=1, validation_type='Blind',
            scenario=ValidationScenario.EEA38, confusion_matrix_type=ConfusionMatrixType.GRAMDAgreement,
            map_column="GRAME2023_Map", val_column=None, num_mowing_instances=4,
            mowing_instance_columns=mowing_instance_columns, validation_gdf=validation_gdf_gramd, group_name=None,
            product_layer_name='Test', files_created_num=Counter()
        )
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, gramd_agreement_table_df)


class TestCreateGramdConfusionMatrix:
    def test_returns_correct_gramd_confusion_matrix_dataframe(self, validation_gdf_gramd, gramd_confusion_matrix_df):
        mowing_instance_columns = [f"GRAMD23_{i}_Val" for i in range(1, 5)]
        actual_df = create_gramd_confusion_matrix(validation_gdf_gramd, map_column=f"GRAME2023_Map",
                                                  val_column=f"GRAMD23_Val_Count", num_mowing_instances=4)
        assert_frame_equal(actual_df, gramd_confusion_matrix_df)


class TestCreateGramdAgreementTable:
    def test_returns_correct_gramd_agreement_table_dataframe(self, validation_gdf_gramd, gramd_agreement_table_df):
        mowing_instance_columns = [f"GRAMD23_{i}_Val" for i in range(1, 5)]
        actual_df = create_gramd_agreement_table(validation_gdf_gramd, map_column=f"GRAME2023_Map",
                                                 num_mowing_instances=4, mowing_instance_columns=mowing_instance_columns)
        assert_frame_equal(actual_df, gramd_agreement_table_df)
