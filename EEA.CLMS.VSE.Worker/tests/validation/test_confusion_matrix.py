from collections import Counter
from decimal import Decimal
from pathlib import Path

import geopandas
from geopandas.testing import assert_geodataframe_equal
import numpy as np
import pandas as pd
from pandas.testing import assert_frame_equal
import pytest
from shapely import Point

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.estimator_method import EstimatorMethod
from clms_vse.repo.file_type import FileType
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.validation.clms_vse_exception import ClmsVseException
import clms_vse.validation.confusion_matrix
from clms_vse.validation.confusion_matrix import (
    ConfusionMatrixType,
    main,
    add_missing_classes,
    apply_aggregated_categories,
    calculate_accuracy,
    calculate_accuracy_standard_error_ratio_estimator,
    calculate_accuracy_standard_error_stratified_estimator,
    calculate_classes_accuracies,
    calculate_overall_accuracy,
    calculate_overall_accuracy_standard_error_ratio_estimator,
    calculate_overall_accuracy_standard_error_stratified_estimator,
    calculate_overall_accuracy_and_margin_of_error,
    calculate_stratum_covariance,
    calculate_stratum_indicator_sample_variance,
    categorise_columns_into_bins,
    coerce_axis_labels_to_int,
    convert_weight_column,
    create_accuracy_table_plot,
    create_confusion_matrix_plot,
    create_count_confusion_matrix,
    create_output_csv,
    create_output_png,
    create_output_files,
    create_overall_accuracy_table,
    create_weighted_confusion_matrix,
    process_validation_data,
    sort_accuracy_matrix_label
)
from clms_vse.validation import utils
from clms_vse.validation.validation_scenario import ValidationScenario


@pytest.fixture
def validation_gdf_categorical():
    # Based on the numerical example in Stehman (2014)
    return geopandas.GeoDataFrame({
        'Map': [1] * 7 + [2] * 3 + [1] + [2] * 11 + [3] * 6 + [2] * 2 + [4] * 10,
        'Val': [1] * 5 + [3, 2, 1, 2, 3, 1] + [2] * 5 + [1] * 2 + [2] * 2 +
               [3] * 5 + [4] * 2 + [2] * 2 + [1] + [4] * 7 + [3] * 2 + [2],
        'Strata': [10] * 10 + [11] * 10 + [12] * 10 + [13] * 10,
        'Weight': [4000] * 10 + [3000] * 10 + [2000] * 10 + [1000] * 10,
        'BGR': [4] * 10 + [3] * 10 + [2] * 10 + [1] * 10,
        'VA': [4] * 10 + [3] * 10 + [2] * 10 + [1] * 10,
        'geometry': [Point(1, 1)] * 40
    })


@pytest.fixture
def validation_gdf_continuous():
    # Based on the numerical example in Stehman (2014)
    return geopandas.GeoDataFrame({
        'Map': [5.67] * 7 + [23.45] * 3 + [3.45] + [24.68] * 11 + [45.67] * 6 + [43.21] * 2 + [67.89] * 10,
        'Val': [3.45] * 5 + [42.68, 25.89, 1.23, 34.56, 56.78, 7.89] + [24.68] * 5 + [7.89] * 2 + [48.76] * 2 +
               [48.76] * 5 + [62.34] * 2 + [25.68] * 2 + [4.56] + [98.67] * 7 + [67.53] * 2 + [24.56],
        'Strata': [10] * 10 + [11] * 10 + [12] * 10 + [13] * 10,
        'Weight': [4000] * 10 + [3000] * 10 + [2000] * 10 + [1000] * 10,
        'geometry': [Point(1, 1)] * 40
    })


@pytest.fixture
def validation_gdf_olofsson():
    # Based on numerical example in Olofsson (2014), Table 8
    return geopandas.GeoDataFrame({
        'Map': [1] * 75 + [2] * 75 + [3] * 165 + [4] * 325,
        'Val': [1] * 66 + [3] * 5 + [4] * 4 +
               [2] * 55 + [3] * 8 + [4] * 12 +
               [1] * 1 + [3] * 153 + [4] * 11 +
               [1] * 2 + [2] * 1 + [3] * 9 + [4] * 313,
        'Weight': [2666.66666666667] * 75 + [2000] * 75 + [19393.9393939394] * 165 + [19846.1538461538] * 325,
        'BGR': ['BGR'] * 640,
        'VA': ['VA'] * 640,
        'geometry': [Point(1, 1)] * 640
    })


@pytest.fixture
def count_confusion_matrix_df():
    count_confusion_matrix_df = pd.DataFrame({
        1: [6, 4, 0, 0, 10],
        2: [1, 9, 1, 1, 12],
        3: [1, 3, 3, 2, 9],
        4: [0, 0, 2, 7, 9],
        'Total': [8, 16, 6, 10, 40]
    }, index=pd.Series([1, 2, 3, 4, 'Total'], name='Map'))
    count_confusion_matrix_df.columns.name = 'Val'

    return count_confusion_matrix_df


@pytest.fixture
def weighted_confusion_matrix_df():
    weighted_confusion_matrix_df = pd.DataFrame({
        1: [23000., 12000., np.nan, np.nan, 35000.],
        2: [4000., 27000., 2000., 1000., 34000.],
        3: [4000., 8000., 6000., 2000., 20000.],
        4: [np.nan, np.nan, 4000., 7000., 11000.],
        'Total': [31000., 47000., 12000., 10000., 100000.]
    }, index=pd.Series([1, 2, 3, 4, 'Total'], name='Map'))
    weighted_confusion_matrix_df.columns.name = 'Val'

    return weighted_confusion_matrix_df


@pytest.fixture
def accuracy_df():
    accuracy_df = pd.DataFrame({
        'user_accuracy': [0.741935, 0.574468, 0.5, 0.7],
        'user_accuracy_margin_of_error': [0.32254298446049984, 0.24461246275660806, 0.42172485325369646, 0.29939494540378153],
        'producer_accuracy': [0.657143, 0.794118, 0.3, 0.636364],
        'producer_accuracy_margin_of_error': [0.28955432420647204, 0.2284716105527819, 0.2948698243858353, 0.3181554041962118],
        'f1_score': [0.69697, 0.666667, 0.375, 0.666667]
    }, index=pd.Series([1, 2, 3, 4], dtype='object', name='Map'))

    return accuracy_df


@pytest.fixture()
def count_confusion_matrix_df_olofsson():
    # NOTE: from Olofsson (2014), Table 8
    count_confusion_matrix_df = pd.DataFrame({
        1: [66, 0, 1, 2, 69],
        2: [0, 55, 0, 1, 56],
        3: [5, 8, 153, 9, 175],
        4: [4, 12, 11, 313, 340],
        'Total': [75, 75, 165, 325, 640]
    }, index=pd.Series([1, 2, 3, 4, 'Total'], name='Map'))
    count_confusion_matrix_df.columns.name = 'Val'

    return count_confusion_matrix_df


@pytest.fixture()
def weighted_confusion_matrix_df_olofsson():
    # NOTE: from Olofsson (2014), Table 9 multiplied by the number of pixel divided by the number of samples per strata
    #       to be representative of the weighted confusion matrix created by the VSE
    weighted_confusion_matrix_df = pd.DataFrame({
        1: [176000, 0, 19394, 39692, 235086],
        2: [0, 110000, 0, 19846, 129846],
        3: [13333, 16000, 2967273, 178615, 3175221],
        4: [10667, 24000, 213333, 6211846, 6459846],
        'Total': [200000, 150000, 3200000, 6450000, 10000000]
    }, index=pd.Series([1, 2, 3, 4, 'Total'], name='Map'))
    weighted_confusion_matrix_df.columns.name = 'Val'

    return weighted_confusion_matrix_df


@pytest.fixture()
def accuracy_df_olofsson():
    # NOTE: from Olofsson (2014), accuracy and margin of error in section 5.2.1. Differences in values can be attributed
    #       to rounding in article
    accuracy_df = pd.DataFrame({
        'user_accuracy': [0.88, 0.73333, 0.927272, 0.96307692],
        'user_accuracy_margin_of_error': [0.07404098207767795, 0.10075701452492515, 0.03974534828676474, 0.02053350706465911],
        'producer_accuracy': [0.7486614, 0.8471564, 0.93450891, 0.9616089],
        'producer_accuracy_margin_of_error': [0.21330985, 0.25440836, 0.03432442, 0.01836154],
        'f1_score': [0.8090354550594594, 0.7861466663807951, 0.9308769060711777, 0.9623423858038275]
    }, index=pd.Series([1, 2, 3, 4], dtype='object', name='Map'))

    return accuracy_df


class TestMain:
    test_data_count_confusion_matrix_categorical = [
        ('EEA38', 3, 2, ('EEA38',)),
        ('BGR', 7, 4, ('ALP', 'ATL', 'CON')),
        ('VA', 9, 5, ('BA', 'DEB1', 'FRG0', 'FRG1'))
    ]

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups', test_data_count_confusion_matrix_categorical)
    def test_creates_output_files_for_count_confusion_matrix_categorical(self, monkeypatch, mocker,
                                                                         extracted_validation_filepath_categorical,
                                                                         extracted_report_style_template_filepath,
                                                                         tmp_path, estimator_method, scenario,
                                                                         expected_step_count, expected_file_count,
                                                                         groups):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_categorical
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='CLC18_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Forest Type (FTY)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.CategoricalRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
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
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.Count.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_Count.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_Count.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_Count.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count-1} CSV, '
                                                          f'{expected_file_count-1} PNG, 1 DOCX')


    test_data_count_confusion_matrix_continuous = [
        ('EEA38', 3, 2, ('EEA38',)),
        ('BGR', 3, 2, ('CON',)),
        ('VA', 3, 2, ('DEB1',))
    ]
    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups', test_data_count_confusion_matrix_continuous)
    def test_creates_output_files_for_count_confusion_matrix_continuous(self, monkeypatch, mocker,
                                                                        extracted_validation_filepath_continuous,
                                                                        extracted_report_style_template_filepath,
                                                                        tmp_path, estimator_method, scenario,
                                                                        expected_step_count, expected_file_count,
                                                                        groups):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_continuous
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='TCD21_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Tree Cover Density (TCD)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.ContinuousRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_job_bin_boundaries',
                            return_value=[0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100])
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
        mocker.patch.object(ClmsVseRepo, 'get_job_is_first_bin_separate', return_value=False)
        mock_insert_step_file = mocker.patch.object(ClmsVseRepo, 'insert_step_file')
        mock_insert_step_activity = mocker.patch.object(ClmsVseRepo, 'insert_step_activity')

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.Count.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_Count.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_Count.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_Count.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count - 1} CSV, '
                                                          f'{expected_file_count - 1} PNG, 1 DOCX')


    test_data_weighted_confusion_matrix_categorical = [
        ('EEA38', 3, 2, ('EEA38',)),
        ('BGR', 7, 4, ('ALP', 'ATL', 'CON')),
        ('VA', 9, 5, ('BA', 'DEB1', 'FRG0', 'FRG1'))
    ]

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups', test_data_weighted_confusion_matrix_categorical)
    def test_creates_output_files_for_weighted_confusion_matrix_categorical(self, monkeypatch, mocker,
                                                                            extracted_validation_filepath_categorical,
                                                                            extracted_report_style_template_filepath,
                                                                            tmp_path, estimator_method, scenario,
                                                                            expected_step_count, expected_file_count,
                                                                            groups):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_categorical
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='CLC18_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Forest Type (FTY)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.CategoricalRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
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
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.Weighted.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_Weighted.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_Weighted.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_Weighted.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count-1} CSV, '
                                                          f'{expected_file_count-1} PNG, 1 DOCX')


    test_data_weighted_confusion_matrix_continuous = [
        ('EEA38', 3, 2, ('EEA38',)),
        ('BGR', 3, 2, ('CON',)),
        ('VA', 3, 2, ('DEB1',))
    ]
    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups',
                             test_data_weighted_confusion_matrix_continuous)
    def test_creates_output_files_for_weighted_confusion_matrix_continuous(self, monkeypatch, mocker,
                                                                           extracted_validation_filepath_continuous,
                                                                           extracted_report_style_template_filepath,
                                                                           tmp_path, scenario, estimator_method,
                                                                           expected_step_count, expected_file_count,
                                                                           groups):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_continuous
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='TCD21_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Tree Cover Density (TCD)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.ContinuousRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_job_bin_boundaries',
                            return_value=[0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100])
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
        mocker.patch.object(ClmsVseRepo, 'get_job_is_first_bin_separate', return_value=False)
        mock_insert_step_file = mocker.patch.object(ClmsVseRepo, 'insert_step_file')
        mock_insert_step_activity = mocker.patch.object(ClmsVseRepo, 'insert_step_activity')

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.Weighted.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_Weighted.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_Weighted.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_Weighted.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count-1} CSV, '
                                                          f'{expected_file_count-1} PNG, 1 DOCX')


    test_data_accuracy_categorical = [
        ('EEA38', 5, 3, ('EEA38', 'Overall')),
        ('BGR', 9, 5, ('ALP', 'ATL', 'CON', 'Overall')),
        ('VA', 11, 6, ('BA', 'DEB1', 'FRG0', 'FRG1', 'Overall'))
    ]

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups', test_data_accuracy_categorical)
    def test_creates_output_files_for_accuracy_table_categorical(self, monkeypatch, mocker,
                                                                 extracted_validation_filepath_categorical,
                                                                 extracted_report_style_template_filepath, tmp_path,
                                                                 scenario, expected_step_count, expected_file_count,
                                                                 groups, estimator_method):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_categorical
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='CLC18_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Forest Type (FTY)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.CategoricalRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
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
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.Accuracy.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_Accuracy.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_Accuracy.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_Accuracy.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count-1} CSV, '
                                                          f'{expected_file_count-1} PNG, 1 DOCX')

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    def test_applies_aggregated_categories_to_weighted_confusion_matrix_categorical(self, monkeypatch, mocker,
                                                                                    extracted_validation_filepath_categorical,
                                                                                    extracted_report_style_template_filepath,
                                                                                    tmp_path, estimator_method):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_categorical
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        # Capture the post-aggregation confusion matrix dataframe that would be written to CSV
        captured_result_dfs = []

        def capture_create_output_csv(result_df, *args, **kwargs):
            captured_result_dfs.append(result_df.copy(deep=True))

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='CLC18_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Forest Type (FTY)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.CategoricalRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
        mocker.patch.object(ClmsVseRepo, 'insert_step_file')
        mocker.patch.object(ClmsVseRepo, 'insert_step_activity')

        mocker.patch.object(
            ClmsVseRepo,
            'get_job_aggregated_categories',
            return_value=[
                {'DisplayName': 'test_class_1', 'Values': [1, 2]},
                {'DisplayName': 'test_class_2', 'Values': [6, 7]},
            ]
        )

        mocker.patch.object(
            clms_vse.validation.confusion_matrix,
            'create_output_csv',
            side_effect=capture_create_output_csv
        )
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)

        main(4, 2, scenario='EEA38', confusion_matrix_type=ConfusionMatrixType.Weighted.value)

        result_df = captured_result_dfs[0]

        # Get a set of all row/column labels
        labels = set(result_df.index.astype(str)) | set(result_df.columns.astype(str))

        # Aggregated classes should exist
        assert 'test_class_1' in labels
        assert 'test_class_2' in labels
        assert 'Total' in labels

        # Unmapped values should still exist as separate classes
        assert '3' in labels
        assert '5' in labels

        # Mapped values should not appear anymore
        assert '1' not in labels
        assert '2' not in labels
        assert '6' not in labels
        assert '7' not in labels

    test_data_accuracy_continuous = [
        ('EEA38', 5, 3, ('EEA38', 'Overall')),
        ('BGR', 5, 3, ('CON', 'Overall')),
        ('VA', 5, 3, ('DEB1', 'Overall'))
    ]

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    @pytest.mark.parametrize('scenario, expected_step_count, expected_file_count, groups', test_data_accuracy_continuous)
    def test_creates_output_files_for_accuracy_table_continuous(self, monkeypatch, mocker,
                                                                extracted_validation_filepath_continuous,
                                                                extracted_report_style_template_filepath, tmp_path,
                                                                scenario, expected_step_count, expected_file_count,
                                                                groups, estimator_method):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_continuous
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='TCD21_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Tree Cover Density (TCD)')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.ContinuousRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=estimator_method)
        mocker.patch.object(ClmsVseRepo, 'get_job_bin_boundaries', return_value=[0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100])
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
        mocker.patch.object(ClmsVseRepo, 'get_job_is_first_bin_separate', return_value=False)
        mock_insert_step_file = mocker.patch.object(ClmsVseRepo, 'insert_step_file')
        mock_insert_step_activity = mocker.patch.object(ClmsVseRepo, 'insert_step_activity')

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        main(4, 2, scenario=scenario, confusion_matrix_type=ConfusionMatrixType.Accuracy.value)
        assert len(list(tmp_path.glob('*'))) == expected_file_count

        # Assert insert records to database
        for group in groups:
            mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                                  f'OutputPng_4_Blind_{scenario}_{group}_Accuracy.png')

            mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                                  f'OutputCsv_4_Blind_{scenario}_{group}_Accuracy.csv')

            mock_insert_step_file.assert_any_call(2, FileType.OutputDocx, mocker.ANY,
                                                  f'OutputDocx_4_{scenario}_Tables_Accuracy.docx')

        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'{expected_step_count} files created: {expected_file_count-1} CSV, '
                                                          f'{expected_file_count-1} PNG, 1 DOCX')


    def test_raises_clms_vse_exception_if_excluded_values_not_defined_for_product_layer(self, monkeypatch, mocker,
                                                                                        extracted_validation_filepath_categorical,
                                                                                        extracted_report_style_template_filepath):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_categorical
            }

        def mock_get_report_style_template(*args):
            return extracted_report_style_template_filepath

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='CLC18_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='N2K Status')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_type', return_value=ProductLayerType.CategoricalRaster)
        mocker.patch.object(ClmsVseRepo, 'get_job_product_estimator_method', return_value=EstimatorMethod.RatioEstimator)
        mocker.patch.object(ClmsVseRepo, 'get_report_style_template', mock_get_report_style_template)
        mocker.patch.object(ClmsVseRepo, 'get_job_aggregated_categories', return_value=[])

        with pytest.raises(ClmsVseException) as e:
            main(4, 2, scenario='EEA38', confusion_matrix_type=ConfusionMatrixType.Accuracy.value)

        assert 'Excluded values not defined for product layer: N2K Status' in str(e.value)


class TestCategoriseColumnsIntoBins:
    # Bin boundaries to expected labels for each of the test values
    test_data = [
        (
            [0, 20, 40, 60, 80],
            ['>0-20', '>40-60', '>60-80', '>20-40', '0', '0', '>40-60', '>0-20', '>60-80']
        ),
        (
            [0, 10, 30, 50, 80],
            ['>0-10', '>50-80', '>50-80', '>10-30', '0', '0', '>30-50', '>0-10', '>50-80']
        ),
        (
            [0, 5, 10, 20, 80],
            ['>0-5', '>20-80', '>20-80', '>20-80', '0', '0', '>20-80', '>0-5', '>20-80']
        )
    ]

    @pytest.mark.parametrize('bin_boundaries, expected_vals', test_data)
    def test_correctly_categorises_numeric_data_first_bin_separate(self, bin_boundaries, expected_vals):
        test_values = [1.75, 56.32, 65.32, 30, 0, 0, 50, 0.1, 75]

        value_df = geopandas.GeoDataFrame({
            'val': test_values,
            'geometry': [Point(1, 1)] * len(test_values)
        })

        actual = categorise_columns_into_bins(
            value_df.copy(),
            columns=['val'],
            bin_boundaries=bin_boundaries,
            is_first_bin_separate=True
        )

        # Convert expected values to Categorical using the same categories and ordering as the actual data
        # Otherwise the assertion will complain that the attributes are different
        expected = geopandas.GeoDataFrame({
            'val': pd.Categorical(expected_vals, categories=actual['val'].cat.categories, ordered=True),
            'geometry': [Point(1, 1)] * len(expected_vals)
        })

        assert_frame_equal(actual, expected, check_dtype=True)

    test_data_merged = [
        (
            [0, 20, 40, 60, 80],
            ['>=0-20', '>40-60', '>60-80', '>20-40', '>=0-20', '>=0-20', '>40-60', '>=0-20', '>60-80']
        ),
        (
            [0, 10, 30, 50, 80],
            ['>=0-10', '>50-80', '>50-80', '>10-30', '>=0-10', '>=0-10', '>30-50', '>=0-10', '>50-80']
        ),
        (
            [0, 5, 10, 20, 80],
            ['>=0-5', '>20-80', '>20-80', '>20-80', '>=0-5', '>=0-5', '>20-80', '>=0-5', '>20-80']
        )
    ]

    @pytest.mark.parametrize('bin_boundaries, expected_vals', test_data_merged)
    def test_correctly_categorises_numeric_data_first_bin_merged(self, bin_boundaries, expected_vals):
        test_values = [1.75, 56.32, 65.32, 30, 0, 0, 50, 0.1, 75]

        value_df = geopandas.GeoDataFrame({
            'val': test_values,
            'geometry': [Point(1, 1)] * len(test_values)
        })

        actual = categorise_columns_into_bins(
            value_df.copy(),
            columns=['val'],
            bin_boundaries=bin_boundaries,
            is_first_bin_separate=False
        )

        expected = geopandas.GeoDataFrame({
            'val': pd.Categorical(expected_vals, categories=actual['val'].cat.categories, ordered=True),
            'geometry': [Point(1, 1)] * len(expected_vals)
        })

        assert_frame_equal(actual, expected, check_dtype=True)

    def test_raises_exception_for_out_of_range_values(self):
        gdf = geopandas.GeoDataFrame({
            'val': [5, 15, 999],  # 999 should trigger the error
            'geometry': [Point(1, 1)] * 3
        })

        bin_boundaries = [0, 10, 20]

        with pytest.raises(ClmsVseException) as exc_info:
            categorise_columns_into_bins(gdf, columns=['val'], bin_boundaries=bin_boundaries, is_first_bin_separate=True)

        assert 'outside the bin range' in str(exc_info.value)
        assert '999' in str(exc_info.value)

    def test_raises_exception_if_less_than_two_bin_boundaries(self):
        gdf = geopandas.GeoDataFrame({
            'val': [1, 5, 10],
            'geometry': [Point(1, 1)] * 3
        })

        bin_boundaries = [0]  # Only one boundary

        with pytest.raises(ClmsVseException) as exc_info:
            categorise_columns_into_bins(gdf, columns=['val'], bin_boundaries=bin_boundaries, is_first_bin_separate=True)

        assert 'At least two bin boundaries are required.' in str(exc_info.value)

    def test_converts_decimal_bin_boundaries_to_float(self):
        test_values = [0.25, 0.75, 1.5]
        bin_boundaries = [Decimal('0.0'), Decimal('1.5'), Decimal('3.0')]

        gdf = geopandas.GeoDataFrame({
            'val': test_values,
            'geometry': [Point(0, 0)] * len(test_values)
        })

        actual = categorise_columns_into_bins(gdf.copy(), columns=['val'], bin_boundaries=bin_boundaries, is_first_bin_separate=True)

        assert list(actual['val'].cat.categories) == ['0.0', '>0.0-1.5', '>1.5-3.0']

    def test_raises_clms_vse_exception_when_first_bin_separate_and_values_below_first_boundary(self):
        """Values smaller than the first bin boundary should raise an error when is_first_bin_separate=True."""
        gdf = geopandas.GeoDataFrame(
            {'val': [0.5, 1, 5], 'geometry': [Point(0, 0)] * 3}
        )
        with pytest.raises(ClmsVseException) as exc:
            categorise_columns_into_bins(
                gdf, columns=['val'], bin_boundaries=[1, 10, 20], is_first_bin_separate=True
            )
        assert "outside the bin range" in str(exc.value)
        assert "0.5" in str(exc.value)

    def test_raises_clms_vse_exception_when_no_first_bin_separate_and_values_below_first_boundary(self):
        """Values smaller than the first bin boundary should raise an error when is_first_bin_separate=False."""
        gdf = geopandas.GeoDataFrame(
            {'val': [0.5, 1, 5], 'geometry': [Point(0, 0)] * 3}
        )
        with pytest.raises(ClmsVseException) as exc:
            categorise_columns_into_bins(
                gdf, columns=['val'], bin_boundaries=[1, 10, 20], is_first_bin_separate=False
            )
        assert "outside the bin range" in str(exc.value)
        assert "0.5" in str(exc.value)


class TestProcessValidationData:
    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    def test_generates_files_for_count_confusion_matrix(self, mocker, monkeypatch, tmp_path, validation_gdf_categorical,
                                                        estimator_method, count_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        count_confusion_matrix_df.loc['producer_accuracy'] = [0.6, 0.75, 0.3333333333333333, 0.7777777777777778, np.nan]
        count_confusion_matrix_df.loc['user_accuracy'] = [0.75, 0.5625, 0.5, 0.7, np.nan]

        assert len(list(tmp_path.glob('*'))) == 0
        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Count, 'Val', 'Weight', validation_gdf_categorical, None,
                                         'Test', Counter(), [], estimator_method)
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, count_confusion_matrix_df)

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    def test_generates_files_for_weighted_confusion_matrix(self, mocker, monkeypatch, tmp_path,
                                                           validation_gdf_categorical, estimator_method,
                                                           weighted_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        weighted_confusion_matrix_df.loc['producer_accuracy'] = [0.657143, 0.794118, 0.3, 0.636364, np.nan]
        weighted_confusion_matrix_df.loc['user_accuracy'] = [0.741935, 0.574468, 0.5, 0.7, np.nan]

        assert len(list(tmp_path.glob('*'))) == 0
        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Weighted, 'Val', 'Weight', validation_gdf_categorical,
                                         None, 'Test', Counter(), [], estimator_method)
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, weighted_confusion_matrix_df)

    def test_generates_files_for_accuracy_table_categorical(self, mocker, monkeypatch, tmp_path,
                                                            validation_gdf_categorical, accuracy_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Accuracy, 'Val', 'Weight', validation_gdf_categorical,
                                         None, 'Test', Counter(), [], EstimatorMethod.RatioEstimator)
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, accuracy_df)

    def test_generates_files_for_accuracy_table_continuous(self, mocker, monkeypatch, tmp_path,
                                                           validation_gdf_continuous):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Group data into categories
        validation_gdf_continuous = categorise_columns_into_bins(validation_gdf_continuous,
                                                                 columns=(utils.MAP_COLUMN, 'Val'),
                                                                 bin_boundaries=[0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
                                                                 is_first_bin_separate=True)

        expected = pd.DataFrame({
            'user_accuracy': [np.nan, 0.74194, np.nan, 0.34884, np.nan, 0.375, np.nan, 0.2, np.nan, np.nan, np.nan],
            'user_accuracy_margin_of_error': [np.nan, 0.32254298446049984, np.nan, 0.24125928703528873, np.nan, 0.35362703987864574, np.nan, 0.26133333333333336, np.nan, np.nan, np.nan],
            'producer_accuracy': [np.nan, 0.6571428571428571, np.nan, 0.625, 0.0, 0.3, 0.0, 0.3333333333333333, np.nan, np.nan, 0.0],
            'producer_accuracy_margin_of_error': [np.nan, 0.28955432420647204, np.nan, 0.2937052599236012, np.nan, 0.2974640370420151, np.nan, 0.4106457158890765, np.nan, np.nan, np.nan],
            'f1_score': [np.nan, 0.69697, np.nan, 0.44776, np.nan, 0.33333, np.nan, 0.25, np.nan, np.nan, np.nan]
        }, index=pd.Index(['0', '>0-10', '>10-20', '>20-30', '>30-40', '>40-50', '>50-60', '>60-70', '>70-80', '>80-90', '>90-100'], name='Map'))

        assert len(list(tmp_path.glob('*'))) == 0
        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Accuracy, 'Val', 'Weight', validation_gdf_continuous, None,
                                         'Test', Counter(), [], EstimatorMethod.RatioEstimator)
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, expected)

    def test_generates_files_for_accuracy_table_stratified_estimator(self, mocker, monkeypatch, tmp_path,
                                                                     validation_gdf_olofsson, accuracy_df_olofsson):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Accuracy, 'Val', 'Weight', validation_gdf_olofsson, None,
                                         'Test', Counter(), [], EstimatorMethod.StratifiedEstimator)
        assert len(list(tmp_path.glob('*'))) == 1

        assert_frame_equal(actual, accuracy_df_olofsson)

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    def test_missing_classes_are_added_to_count_matrix(self, mocker, monkeypatch, tmp_path, validation_gdf_categorical,
                                                      estimator_method):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        count_confusion_matrix_df = pd.DataFrame({
            1: [6, 4, 0, 0, 0, 0, 10, 0.6, 0.75],
            2: [1, 9, 1, 1, 0, 0, 12, 0.75, 0.5625],
            3: [1, 3, 3, 2, 0, 0, 9, 0.3333333333333333, 0.5],
            4: [0, 0, 2, 7, 0, 0, 9, 0.7777777777777778, 0.7],
            8: [0] * 7 + [np.nan] * 2,
            9: [0] * 7 + [np.nan] * 2,
            'Total': [8, 16, 6, 10, 0, 0, 40, np.nan, np.nan]
        }, index=pd.Series([1, 2, 3, 4, 8, 9, 'Total', 'producer_accuracy', 'user_accuracy'], name='Map'))
        count_confusion_matrix_df.columns.name = 'Val'

        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Count, 'Val', 'Weight', validation_gdf_categorical, None,
                                         'Test', Counter(), [1, 2, 3, 4, 8, 9], estimator_method)

        assert_frame_equal(actual, count_confusion_matrix_df)

    @pytest.mark.parametrize('estimator_method', [EstimatorMethod.RatioEstimator, EstimatorMethod.StratifiedEstimator])
    def test_missing_classes_added_to_weighted_matrix(self, mocker, monkeypatch, tmp_path, validation_gdf_categorical,
                                                      estimator_method):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        weighted_confusion_matrix_df = pd.DataFrame({
            1: [23000., 12000., np.nan, np.nan, np.nan, np.nan, 35000., 0.657143, 0.741935],
            2: [4000., 27000., 2000., 1000., np.nan, np.nan, 34000., 0.794118, 0.574468],
            3: [4000., 8000., 6000., 2000., np.nan, np.nan, 20000., 0.3, 0.5],
            4: [np.nan, np.nan, 4000., 7000., np.nan, np.nan, 11000., 0.636364, 0.7],
            8: [np.nan] * 9,
            9: [np.nan] * 9,
            'Total': [31000., 47000., 12000., 10000., np.nan, np.nan, 100000., np.nan, np.nan]
        }, index=pd.Series([1, 2, 3, 4, 8, 9, 'Total', 'producer_accuracy', 'user_accuracy'], name='Map'))
        weighted_confusion_matrix_df.columns.name = 'Val'

        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Weighted, 'Val', 'Weight', validation_gdf_categorical,
                                         None, 'Test', Counter(), [1, 2, 3, 4, 8, 9], estimator_method)

        assert_frame_equal(actual, weighted_confusion_matrix_df)

    def test_missing_rows_are_added_to_accuracy_table(self, mocker, monkeypatch, tmp_path, validation_gdf_categorical,
                                                      accuracy_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        accuracy_df.loc[8] = np.nan
        accuracy_df.loc[9] = np.nan
        accuracy_df.index = accuracy_df.index.astype(object)

        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38,
                                         ConfusionMatrixType.Accuracy, 'Val', 'Weight', validation_gdf_categorical,
                                         None, 'Test', Counter(), [1, 2, 3, 4, 8, 9], EstimatorMethod.RatioEstimator)

        assert_frame_equal(actual, accuracy_df)

class TestCreateCountConfusionMatrix:
    def test_returns_correct_count_confusion_matrix_dataframe(self, validation_gdf_categorical, count_confusion_matrix_df):
        actual_df = create_count_confusion_matrix(validation_gdf_categorical, 'Val')

        assert_frame_equal(actual_df, count_confusion_matrix_df)


class TestCreateWeightedConfusionMatrix:
    def test_returns_correct_weighted_confusion_matrix_dataframe(self, validation_gdf_categorical, weighted_confusion_matrix_df):
        actual_df = create_weighted_confusion_matrix(validation_gdf_categorical, 'Val', 'Weight')

        assert_frame_equal(actual_df, weighted_confusion_matrix_df, check_dtype=False)


class TestCalculateClassesAccuracies:
    def test_returns_correct_accuracies_dataframe_ratio_estimator(self, weighted_confusion_matrix_df,
                                                                  count_confusion_matrix_df,
                                                                  validation_gdf_categorical, accuracy_df):
        actual_df = calculate_classes_accuracies(weighted_confusion_matrix_df, count_confusion_matrix_df,
                                                 validation_gdf_categorical, 'Map', 'Val', 'Weight',
                                                 EstimatorMethod.RatioEstimator)

        assert_frame_equal(actual_df, accuracy_df)

    def test_returns_correct_accuracies_dataframe_stratified_estimator(self, weighted_confusion_matrix_df_olofsson,
                                                                       count_confusion_matrix_df_olofsson,
                                                                       validation_gdf_olofsson, accuracy_df_olofsson):
        actual_df = calculate_classes_accuracies(weighted_confusion_matrix_df_olofsson,
                                                 count_confusion_matrix_df_olofsson, validation_gdf_olofsson, 'Map',
                                                 'Val', 'Weight', EstimatorMethod.StratifiedEstimator)

        assert_frame_equal(actual_df, accuracy_df_olofsson)


class TestCalculateAccuracy:
    @pytest.mark.parametrize('class_value, expected', [(5, 0.1), (6, 0.2), (7, 0.3), (8, 0.4)])
    def test_returns_correct_accuracy_if_class_in_index(self, class_value, expected):
        values = pd.Series([1, 2, 3, 4, 10],
                           index=[5, 6, 7, 8, 'Total'],
                           name=class_value)

        actual = calculate_accuracy(values)

        assert actual == expected

    def test_returns_zero_if_no_value_if_class_not_in_index(self):
        values = pd.Series([1, 2, 3, 4, 10],
                           index=[5, 6, 7, 8, 'Total'],
                           name=10)

        actual = calculate_accuracy(values)

        assert actual == 0


class TestCalculateAccuracyStandardErrorRatioEstimator:
    test_data_user_accuracy = [
        (0.741935, 31000, 1, 0.1645627511217205),
        (0.574468, 47000, 2, 0.12480227363399948),
        (0.5, 12000, 3, 0.2151657414559676),
        (0.7, 10000, 4, 0.15275252316519466)
    ]

    @pytest.mark.parametrize('accuracy, class_total_weights, class_value, expected', test_data_user_accuracy)
    def test_returns_correct_user_accuracy_standard_error_ratio_estimator(self, validation_gdf_categorical, accuracy,
                                                                          class_total_weights, class_value, expected):
        actual = calculate_accuracy_standard_error_ratio_estimator(validation_gdf_categorical, accuracy, class_total_weights,
                                                                   class_value, 'Map', 'Map', 'Val', 'Weight')

        assert actual == expected

    test_data_producer_accuracy = [
        (0.657143, 35000, 1, 0.14773179957314325),
        (0.794118, 34000, 2, 0.1165671663873178),
        (0.3, 20000, 3, 0.1504437879519568),
        (0.636364, 11000, 4, 0.1623242538858441)
    ]

    @pytest.mark.parametrize('accuracy, class_total_weights, class_value, expected', test_data_producer_accuracy)
    def test_returns_correct_producer_accuracy_standard_error_ratio_estimator(self, validation_gdf_categorical, accuracy,
                                                                              class_total_weights, class_value, expected):
        actual = calculate_accuracy_standard_error_ratio_estimator(validation_gdf_categorical, accuracy, class_total_weights,
                                                                   class_value, 'Val', 'Map', 'Val', 'Weight')

        assert actual == expected


class TestCalculateAccuracyStandardErrorStratifiedEstimator:
    test_data_user_accuracy = [
        (1, 0.037776011264121404),
        (2, 0.051406640063737324),
        (3, 0.020278238921818743),
        (4, 0.010476279114621996)
    ]

    @pytest.mark.parametrize('class_value, expected', test_data_user_accuracy)
    def test_returns_correct_user_accuracy_standard_error_stratified_estimator(self, class_value, expected,
                                                                               count_confusion_matrix_df_olofsson,
                                                                               weighted_confusion_matrix_df_olofsson):
        actual = calculate_accuracy_standard_error_stratified_estimator(weighted_confusion_matrix_df_olofsson,
                                                                        count_confusion_matrix_df_olofsson, class_value,
                                                                        is_producer=False)

        assert actual == expected

    test_data_producer_accuracy = [
        (1, 0.1088316695254901),
        (2, 0.12980033291201207),
        (3, 0.01751246419155199),
        (4, 0.009368130344637494)
    ]

    @pytest.mark.parametrize('class_value, expected', test_data_producer_accuracy)
    def test_returns_correct_producer_accuracy_standard_error_stratified_estimator(self, class_value, expected,
                                                                                   count_confusion_matrix_df_olofsson,
                                                                                   weighted_confusion_matrix_df_olofsson):
        actual = calculate_accuracy_standard_error_stratified_estimator(weighted_confusion_matrix_df_olofsson,
                                                                        count_confusion_matrix_df_olofsson, class_value,
                                                                        is_producer=True)

        assert actual == expected


class TestCalculateStratumIndicatorSampleVariance:
    # NOTE: Test data based on Stehman (2014) numerical examples
    test_data = [
        (pd.Series([True, True, True, True, True, False, False, True, False, False]), 0.2666666666666667),
        (pd.Series([False, False, False, False, False, True, False, False, False, True]), 0.1777777777777778),
        (pd.Series([False, False, False, False, False, False, False, True, True, True]), 0.2333333333333333)
    ]

    @pytest.mark.parametrize('indicator, expected', test_data)
    def test_returns_correct_stratum_indicator_sample_variance_value(self, indicator, expected):
        actual = calculate_stratum_indicator_sample_variance(indicator)

        assert actual == expected


class TestCalculateStratumCovariance:
    # NOTE: Test data based on Stehman (2014) numerical examples
    test_data = [
        (pd.Series([False, True, True, True, True, True, False, False, True, True]),
         pd.Series([False, True, True, True, True, True, True, True, True, True]), 0.07777777777777777),
        (pd.Series([False, False, False, False, False, False, False, False, True, False]),
         pd.Series([False, False, False, False, False, False, True, False, True, False]), 0.0888888888888889),
        (pd.Series([False, True, True, True, True, True, False, False, True, True]),
         pd.Series([False, True, True, True, True, True, False, False, True, True]), 0.23333333333333334)
    ]

    @pytest.mark.parametrize('y_indicator, x_indicator, expected', test_data)
    def test_returns_correct_stratum_covariance_value(self, y_indicator, x_indicator, expected):
        actual = calculate_stratum_covariance(y_indicator, x_indicator)

        assert actual == expected


class TestAddMissingClasses:
    def test_returns_added_classes_accuracy(self, accuracy_df):
        indexes_to_add = [0, 5, 10]
        expected = pd.DataFrame({
            'user_accuracy': [None, 0.741935, 0.574468, 0.5, 0.7, None, None],
            'user_accuracy_margin_of_error': [None, 0.32254298446049984, 0.24461246275660806, 0.42172485325369646, 0.29939494540378153, None, None],
            'producer_accuracy': [None, 0.657143, 0.794118, 0.3, 0.636364, None, None],
            'producer_accuracy_margin_of_error': [None, 0.28955432420647204, 0.2284716105527819, 0.2948698243858353, 0.3181554041962118, None, None],
            'f1_score': [None, 0.69697, 0.666667, 0.375, 0.666667, None, None]
        }, index=pd.Series([0, 1, 2, 3, 4, 5, 10], dtype='int64', name='Map'))

        actual = add_missing_classes(accuracy_df, indexes_to_add, ConfusionMatrixType.Accuracy)

        assert_frame_equal(actual, expected)

    def test_returns_added_classes_weighted(self, weighted_confusion_matrix_df):
        indexes_to_add = [0, 5, 10]
        expected = pd.DataFrame({
            0: [np.nan, np.nan, np.nan, np.nan, np.nan, np.nan, np.nan, np.nan],
            1: [np.nan, 23000., 12000., np.nan, np.nan, np.nan, np.nan, 35000.],
            2: [np.nan, 4000., 27000., 2000., 1000., np.nan, np.nan, 34000.],
            3: [np.nan, 4000., 8000., 6000., 2000., np.nan, np.nan, 20000.],
            4: [np.nan, np.nan, np.nan, 4000., 7000., np.nan, np.nan, 11000.],
            5: [np.nan, np.nan, np.nan, np.nan, np.nan, np.nan, np.nan, np.nan],
            10: [np.nan, np.nan, np.nan, np.nan, np.nan, np.nan, np.nan, np.nan],
            'Total': [np.nan, 31000., 47000., 12000., 10000., np.nan, np.nan, 100000.]
        }, index=pd.Series([0, 1, 2, 3, 4, 5, 10, 'Total'], name='Map'))
        expected.columns.name = 'Val'

        actual = add_missing_classes(weighted_confusion_matrix_df, indexes_to_add, ConfusionMatrixType.Weighted)

        assert_frame_equal(actual, expected)

    def test_returns_added_classes_count(self, count_confusion_matrix_df):
        indexes_to_add = [0, 5, 10]
        expected = pd.DataFrame({
            0: [0, 0, 0, 0, 0, 0, 0, 0],
            1: [0, 6, 4, 0, 0, 0, 0, 10],
            2: [0, 1, 9, 1, 1, 0, 0, 12],
            3: [0, 1, 3, 3, 2, 0, 0, 9],
            4: [0, 0, 0, 2, 7, 0, 0, 9],
            5: [0, 0, 0, 0, 0, 0, 0, 0],
            10: [0, 0, 0, 0, 0, 0, 0, 0],
            'Total': [0, 8, 16, 6, 10, 0, 0, 40]
        }, index=pd.Series([0, 1, 2, 3, 4, 5, 10, 'Total'], name='Map'))
        expected.columns.name = 'Val'

        actual = add_missing_classes(count_confusion_matrix_df, indexes_to_add, ConfusionMatrixType.Count)

        assert_frame_equal(actual, expected)


class TestCalculateOverallAccuracyAndMarginOfError:
    def test_returns_overall_accuracy_dataframe_ratio_estimator(self, weighted_confusion_matrix_df,
                                                                count_confusion_matrix_df, validation_gdf_categorical):
        expected = pd.DataFrame({
            'overall_accuracy': [0.63],
            'overall_accuracy_margin_of_error': [0.16592608796288386]
        }, index=[''])

        actual = calculate_overall_accuracy_and_margin_of_error(weighted_confusion_matrix_df, count_confusion_matrix_df,
                                                                validation_gdf_categorical, 'Map', 'Val', 'Weight',
                                                                EstimatorMethod.RatioEstimator)

        assert_frame_equal(actual, expected)

    def test_returns_overall_accuracy_dataframe_stratified_estimator(self, weighted_confusion_matrix_df_olofsson,
                                                                     count_confusion_matrix_df_olofsson,
                                                                     validation_gdf_olofsson):
        expected = pd.DataFrame({
            'overall_accuracy': [0.9465119],
            'overall_accuracy_margin_of_error': [0.018483615964541077]
        }, index=[''])

        actual = calculate_overall_accuracy_and_margin_of_error(weighted_confusion_matrix_df_olofsson,
                                                                count_confusion_matrix_df_olofsson,
                                                                validation_gdf_olofsson, 'Map', 'Val', 'Weight',
                                                                EstimatorMethod.StratifiedEstimator)

        assert_frame_equal(actual, expected)

    def test_raises_value_error_for_other_estimator_method(self, weighted_confusion_matrix_df,
                                                           count_confusion_matrix_df, validation_gdf_categorical):
        with pytest.raises(ValueError) as e:
            calculate_overall_accuracy_and_margin_of_error(weighted_confusion_matrix_df, count_confusion_matrix_df,
                                                           validation_gdf_categorical, 'Map', 'Val', 'Weight',
                                                           'test')

        assert str(e.value).startswith('Unexpected estimator method: test')


class TestCalculateOverallAccuracy:
    def test_returns_correct_overall_accuracy(self, weighted_confusion_matrix_df):
        expected = 0.63

        actual = calculate_overall_accuracy(weighted_confusion_matrix_df)

        assert actual == expected


class TestCalculateOverallAccuracyStandardErrorRatioEstimator:
    def test_returns_correct_overall_accuracy_standard_error_ratio_estimator(self, validation_gdf_categorical):
        expected = 0.08465616732800196

        actual = calculate_overall_accuracy_standard_error_ratio_estimator(validation_gdf_categorical, 'Map', 'Val', 'Weight')

        assert actual == expected


class TestCalculateOverallAccuracyStandardErrorStratifiedEstimator:
    def test_returns_correct_overall_accuracy_standard_error_stratified_estimator(self,
                                                                                  count_confusion_matrix_df_olofsson,
                                                                                  weighted_confusion_matrix_df_olofsson):
        # NOTE: from Olofsson (2014), overall accuracy margin of error in section 5.2.1 divided by 1.96. Difference in
        #       value can be attributed to rounding in article
        expected = 0.009430416308439325

        actual = calculate_overall_accuracy_standard_error_stratified_estimator(weighted_confusion_matrix_df_olofsson,
                                                                                count_confusion_matrix_df_olofsson)

        assert actual == expected


class TestCreateOutputFiles:
    def test_generates_csv_and_png_for_count_confusion_matrix(self, mocker, monkeypatch, tmp_path,
                                                              count_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Patch plot function to check correct function is called for given confusion matrix type
        mock_plot_function = mocker.patch.object(clms_vse.validation.confusion_matrix, 'create_confusion_matrix_plot')

        assert len(list(tmp_path.glob('*'))) == 0
        create_output_files(count_confusion_matrix_df, ConfusionMatrixType.Count, 'test', 'Blind', 'CLC18', 'ALP', clms_vse_repo,
                            Counter(), 2)
        assert len(list(tmp_path.glob('*'))) == 1

        mock_plot_function.assert_called_once_with(count_confusion_matrix_df, mocker.ANY, 'CLC18 - ALP', ConfusionMatrixType.Count)

    def test_generates_csv_and_png_for_weighted_confusion_matrix(self, mocker, monkeypatch, tmp_path,
                                                                 weighted_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Patch plot function to check correct function is called for given confusion matrix type
        mock_plot_function = mocker.patch.object(clms_vse.validation.confusion_matrix, 'create_confusion_matrix_plot')

        assert len(list(tmp_path.glob('*'))) == 0
        create_output_files(weighted_confusion_matrix_df, ConfusionMatrixType.Weighted, 'test', 'Blind', 'CLC18', 'ALP',
                            clms_vse_repo, Counter(), 2)
        assert len(list(tmp_path.glob('*'))) == 1

        mock_plot_function.assert_called_once_with(weighted_confusion_matrix_df, mocker.ANY, 'CLC18 - ALP', ConfusionMatrixType.Weighted)

    def test_generates_csv_and_png_for_accuracy(self, mocker, monkeypatch, tmp_path, accuracy_df):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Patch plot function to check correct function is called for given confusion matrix type
        mock_plot_function = mocker.patch.object(clms_vse.validation.confusion_matrix, 'create_accuracy_table_plot')

        assert len(list(tmp_path.glob('*'))) == 0
        create_output_files(accuracy_df, ConfusionMatrixType.Accuracy, 'test', 'Blind', 'CLC18', 'ALP', clms_vse_repo, Counter(),
                            2)
        assert len(list(tmp_path.glob('*'))) == 1

        mock_plot_function.assert_called_once_with(accuracy_df, mocker.ANY, 'CLC18 - ALP')


class TestCreateOutputCSV:
    def test_creates_accuracy_confusion_matrix_output_csv(self, mocker, monkeypatch, tmp_path, data_folder, accuracy_df):
        clms_vse_repo = mocker.Mock()

        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Create output CSV
        create_output_csv(accuracy_df, 'test', clms_vse_repo, Counter(), 1, 'test')
        expected = pd.DataFrame([
            [1, 74.2, 32.3, 65.7, 29, 69.7],
            [2, 57.4, 24.5, 79.4, 22.8, 66.7],
            [3, 50, 42.2, 30, 29.5, 37.5],
            [4, 70, 29.9, 63.6, 31.8, 66.7]],
            columns=['Map', 'UA [%]', 'MoE [%]', 'PA [%]', 'MoE [%].1', 'F1 Score [%]']
        )

        # Open the CSV and look at column headings
        output_file = list(tmp_path.glob('*'))[0]
        actual = pd.read_csv(output_file, skiprows=1)
        assert_frame_equal(expected, actual)

    def test_creates_count_confusion_matrix_output_csv(self, mocker, monkeypatch, tmp_path, data_folder, count_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        def mock_get_internal_data_s3_path(key):
                return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Create output CSV
        create_output_csv(count_confusion_matrix_df, 'test', clms_vse_repo, Counter(), 1, 'test')
        expected = pd.DataFrame([
            ['1', 6, 1, 1, 0, 8],
            ['2', 4, 9, 3, 0, 16],
            ['3', 0, 1, 3, 2, 6],
            ['4', 0, 1, 2, 7, 10],
            ['Total', 10, 12, 9, 9, 40]],
            columns=['Map', '1', '2', '3', '4', 'Total']
        )

        # Open the CSV and look at column headings
        output_file = list(tmp_path.glob('*'))[0]
        actual = pd.read_csv(output_file, skiprows=1)
        assert_frame_equal(expected, actual)

    def test_creates_weighted_confusion_matrix_output_csv(self, mocker, monkeypatch, tmp_path, data_folder, weighted_confusion_matrix_df):
        clms_vse_repo = mocker.Mock()

        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Create output CSV
        create_output_csv(weighted_confusion_matrix_df, 'test', clms_vse_repo, Counter(), 1, 'test')
        expected = pd.DataFrame({
            'Map': ['1', '2', '3', '4', 'Total'],
            '1': [23000, 12000, None, None, 35000],
            '2': pd.Series([4000, 27000, 2000, 1000, 34000], dtype=float),
            '3': pd.Series([4000, 8000, 6000, 2000, 20000], dtype=float),
            '4': [None, None, 4000, 7000, 11000],
            'Total': pd.Series([31000, 47000, 12000, 10000, 100000], dtype=float)
        })

        # Open the CSV and look at column headings
        output_file = list(tmp_path.glob('*'))[0]
        actual = pd.read_csv(output_file, skiprows=1)
        assert_frame_equal(expected, actual)


class TestCreateOutputPNG:
    confusion_matrix_types = [
        (ConfusionMatrixType.Accuracy, 'create_accuracy_table_plot'),
        (ConfusionMatrixType.Count, 'create_confusion_matrix_plot'),
        (ConfusionMatrixType.Weighted, 'create_confusion_matrix_plot')
    ]

    @pytest.mark.parametrize('confusion_matrix_type, mock_function', confusion_matrix_types)
    def test_creates_output_png(self, mocker, monkeypatch, tmp_path, data_folder, confusion_matrix_type, mock_function,
                                weighted_confusion_matrix_df, count_confusion_matrix_df, accuracy_df):
        clms_vse_repo = mocker.Mock()

        input_df = None
        if confusion_matrix_type == ConfusionMatrixType.Accuracy:
            input_df = accuracy_df
        if confusion_matrix_type == ConfusionMatrixType.Count:
            input_df = count_confusion_matrix_df
        if confusion_matrix_type == ConfusionMatrixType.Weighted:
            input_df = weighted_confusion_matrix_df

        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method
        mock_plot_function = mocker.patch.object(clms_vse.validation.confusion_matrix, mock_function)

        test_counter = Counter()
        create_output_png(input_df, confusion_matrix_type, 'test', clms_vse_repo, test_counter, 1, 'test')
        assert test_counter['png'] == 1

        if confusion_matrix_type == ConfusionMatrixType.Accuracy:
            mock_plot_function.assert_called_once_with(input_df, mocker.ANY, 'test')
        else:
            mock_plot_function.assert_called_once_with(input_df, mocker.ANY, 'test', confusion_matrix_type)


class TestCreateConfusionMatrixPlot:
    def test_generates_count_confusion_matrix_table_png(self, tmp_path, data_folder, count_confusion_matrix_df):
        # NOTE: testing without extension as internal files won't have extension
        output_path = tmp_path / 'count_confusion_matrix'

        create_confusion_matrix_plot(count_confusion_matrix_df, str(output_path), 'Test', ConfusionMatrixType.Count)

        assert output_path.is_file()

    def test_generates_weighted_confusion_matrix_table_png(self, tmp_path, data_folder, weighted_confusion_matrix_df):
        # NOTE: testing without extension as internal files won't have extension
        output_path = tmp_path / 'weighted_confusion_matrix'

        create_confusion_matrix_plot(weighted_confusion_matrix_df, str(output_path), 'Test', ConfusionMatrixType.Weighted)

        assert output_path.is_file()


class TestCreateAccuracyTablePlot:
    def test_generates_accuracy_table_png(self, tmp_path, data_folder, accuracy_df):
        # NOTE: testing without extension as internal files won't have extension
        output_path = tmp_path / 'accuracy'

        create_accuracy_table_plot(accuracy_df, str(output_path), 'Test')

        assert output_path.is_file()


class TestCreateOverallAccuracyTable:
    # Test data for all three scenarios
    test_data_overall_accuracy_ratio_estimator = [
        (ValidationScenario.EEA38, None,
         pd.DataFrame([['EEA38', 0.63000, 0.165899]],
         columns=[None, 'OA [%]', 'MoE [%]'])
         ),
        (ValidationScenario.BGR, 'BGR',
         pd.DataFrame([[1, 0.7, 0.2992452104879875], [2, 0.4, 0.3199866330541533], [3, 0.8, 0.261289774147543], [4, 0.6, 0.3200266488903697]],
                      columns=['BGR', 'OA [%]', 'MoE [%]'])
         ),
        (ValidationScenario.VA, 'VA',
         pd.DataFrame([[1, 0.7, 0.2992452104879875], [2, 0.4, 0.3199866330541533], [3, 0.8, 0.261289774147543], [4, 0.6, 0.3200266488903697]],
                      columns=['VA', 'OA [%]', 'MoE [%]'])
         )
    ]

    @pytest.mark.parametrize('scenario, group_column, expected', test_data_overall_accuracy_ratio_estimator)
    def test_generates_files_for_overall_accuracy_table_ratio_estimator(self, mocker, monkeypatch, tmp_path,
                                                                        validation_gdf_categorical, scenario,
                                                                        group_column, expected):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        expected['OA [%]'] = (expected['OA [%]'] * 100).round(1)
        expected['MoE [%]'] = (expected['MoE [%]'] * 100).round(1)

        # Create overall accuracy table
        create_overall_accuracy_table(clms_vse_repo, 4, 2, 'Blind', scenario, ConfusionMatrixType.Accuracy,
                                      'Val', 'Weight', group_column, validation_gdf_categorical, 'Test', Counter(),
                                      EstimatorMethod.RatioEstimator, [1, 2, 3, 4])

        # Import overall accuracy table from output file
        output_file = list(tmp_path.glob('*'))[0]
        actual = pd.read_csv(output_file, skiprows=1)
        actual.columns = [col if col != f'Unnamed: {i}' else None for i, col in enumerate(actual.columns)]

        # Assert both overall accuracy tables are equal
        assert_frame_equal(expected, actual)

    # Test data for all three scenarios
    test_data_overall_accuracy_stratified_estimator = [
        (ValidationScenario.EEA38, None,
         pd.DataFrame([['EEA38', 94.7, 1.8]],
         columns=[None, 'OA [%]', 'MoE [%]'])
         ),
        (ValidationScenario.BGR, 'BGR',
         pd.DataFrame([['BGR', 94.7, 1.8]],
                      columns=['BGR', 'OA [%]', 'MoE [%]'])
         ),
        (ValidationScenario.VA, 'VA',
         pd.DataFrame([['VA', 94.7, 1.8]],
                      columns=['VA', 'OA [%]', 'MoE [%]'])
         )
    ]

    @pytest.mark.parametrize('scenario, group_column, expected', test_data_overall_accuracy_stratified_estimator)
    def test_generates_files_for_overall_accuracy_table_stratified_estimator(self, mocker, monkeypatch, tmp_path,
                                                                             validation_gdf_olofsson, scenario,
                                                                             group_column, expected):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        # Create overall accuracy table
        create_overall_accuracy_table(clms_vse_repo, 4, 2, 'Blind', scenario, ConfusionMatrixType.Accuracy,
                                      'Val', 'Weight', group_column, validation_gdf_olofsson, 'Test', Counter(),
                                      EstimatorMethod.StratifiedEstimator, [1, 2, 3, 4])

        # Import overall accuracy table from output file
        output_file = list(tmp_path.glob('*'))[0]
        actual = pd.read_csv(output_file, skiprows=1)
        actual.columns = [col if col != f'Unnamed: {i}' else None for i, col in enumerate(actual.columns)]

        # Assert both overall accuracy tables are equal
        assert_frame_equal(expected, actual)


class TestSortAccuracyMatrixLabel:
    @pytest.mark.parametrize('label, expected', [
        ('5', 5.0),                 # stringified int
        (5, 5.0),                   # actual int
        ('0.46', 0.46),             # decimal number
        ('>10-20', 10.0),           # bounds
        ('>=10-20', 10.0),          # bounds with >=
        ('>0-5', 0.0),              # lower bound 0
        ('>999-1000', 999.0),       # large bounds
        ('>10.5-20.65', 10.5),      # decimal lower bound
        ('>=10.5-20.65', 10.5),      # decimal lower bound with >=
        ('>5-10.75', 5.0),          # decimal upper bound
        ('random', float('inf')),   # random string
        ('>foo-bar', float('inf')), # non-numeric range
        ('', float('inf')),         # empty string
        (None, float('inf')),       # None
    ])
    def test_correctly_sorts_label_or_fallbacks_to_inf(self, label, expected):
        actual = sort_accuracy_matrix_label(label)

        if expected == float('inf'):
            assert actual == float('inf')
        else:
            assert actual == pytest.approx(expected)


class TestCoerceAxisLabelsToInt:
    @pytest.mark.parametrize('input_labels, expected_labels', [
        # Already ints
        ([1, 2, 3], [1, 2, 3]),
        # Float ints
        ([1.0, 2.0, 3.0], [1, 2, 3]),
        # String ints
        (['1', '2', '3'], [1, 2, 3]),
        # String float ints
        (['1.0', '2.0', '3.0'], [1, 2, 3]),
        # Mixed
        ([1, '2', 3.0], [1, 2, 3]),
        # Keep one float
        ([1.0, 2.5, 3], [1, 2.5, 3]),
        # String and ints
        ([1.0, 'abc', 3], [1, 'abc', 3]),
        # With None
        ([1, 2.0, None], [1, 2, None]),
    ])
    def test_list_coercion(self, input_labels, expected_labels):
        actual_labels = coerce_axis_labels_to_int(input_labels)
        assert actual_labels == expected_labels


class TestApplyAggregatedCategories:
    def test_maps_values_and_updates_classes(self, validation_gdf_categorical):
        job_aggregated_categories = [
            {'DisplayName': 'test_class_1', 'Values': [1, 2]},
            {'DisplayName': 'test_class_2', 'Values': [3, 4]}
        ]

        original_gdf = validation_gdf_categorical.copy(deep=True)

        updated_gdf = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map', 'Val']
        )

        # Replace values with their expected class names
        mapping = {
            1: 'test_class_1',
            2: 'test_class_1',
            3: 'test_class_2',
            4: 'test_class_2'
        }

        expected_gdf = original_gdf.copy(deep=True)
        expected_gdf['Map'] = original_gdf['Map'].map(mapping).fillna(original_gdf['Map'])
        expected_gdf['Val'] = original_gdf['Val'].map(mapping).fillna(original_gdf['Val'])

        assert_geodataframe_equal(updated_gdf, expected_gdf, check_dtype=False)

    def test_keeps_unmapped_values_unchanged(self, validation_gdf_categorical):
        job_aggregated_categories = [
            {'DisplayName': 'test_class_1', 'Values': [1, 2]}
            # Leave 3 and 4 unmapped
        ]

        original_gdf = validation_gdf_categorical.copy(deep=True)

        updated_gdf = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map', 'Val']
        )

        mapping = {
            '1': 'test_class_1',
            '2': 'test_class_1',
        }

        expected_gdf = original_gdf.copy(deep=True)
        # Replace values with their expected class names, ignoring values not in a class
        expected_gdf['Map'] = original_gdf['Map'].astype(str).map(mapping).fillna(original_gdf['Map'].astype(str))
        expected_gdf['Val'] = original_gdf['Val'].astype(str).map(mapping).fillna(original_gdf['Val'].astype(str))

        assert_geodataframe_equal(updated_gdf, expected_gdf, check_dtype=False)

    def test_raises_when_value_appears_in_multiple_aggregations(self, validation_gdf_categorical):
        overlapping = [
            {'DisplayName': 'test_class_1', 'Values': [1, 2]},
            {'DisplayName': 'test_class_2', 'Values': [2, 3]}  # 2 appears in both
        ]

        with pytest.raises(ClmsVseException) as exc:
            apply_aggregated_categories(
                validation_gdf_categorical,
                job_aggregated_categories=overlapping,
                columns=['Map', 'Val']
            )

        assert 'appears in more than one aggregated class' in str(exc.value)

    def test_maps_single_value_and_uses_display_name(self, validation_gdf_categorical):
        job_aggregated_categories = [
            {'DisplayName': 'test_class_1', 'Values': [1]},
        ]

        original_gdf = validation_gdf_categorical.copy(deep=True)

        updated_gdf = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map', 'Val']
        )

        mapping = {'1': 'test_class_1'}

        expected_gdf = original_gdf.copy(deep=True)
        expected_gdf['Map'] = original_gdf['Map'].astype(str).map(mapping).fillna(original_gdf['Map'].astype(str))
        expected_gdf['Val'] = original_gdf['Val'].astype(str).map(mapping).fillna(original_gdf['Val'].astype(str))

        assert_geodataframe_equal(updated_gdf, expected_gdf, check_dtype=False)

    def test_duplicate_values_detected_using_different_types(self, validation_gdf_categorical):
        overlapping = [
            {'DisplayName': 'A', 'Values': [1]},
            {'DisplayName': 'B', 'Values': ['1']},
        ]

        with pytest.raises(ClmsVseException):
            apply_aggregated_categories(
                validation_gdf_categorical,
                job_aggregated_categories=overlapping,
                columns=['Map']
            )

    def test_output_values_are_strings_after_mapping(self, validation_gdf_categorical):
        job_aggregated_categories = [
            {'DisplayName': 'A', 'Values': [1]},
        ]

        result = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map']
        )

        assert all(isinstance(value, str) for value in result['Map'])

    def test_unmapped_values_are_string_normalised(self, validation_gdf_categorical):
        # Only map value 1 and leave others untouched
        job_aggregated_categories = [
            {'DisplayName': 'A', 'Values': [1]},
        ]

        result = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map']
        )
        # Unmapped values e.g. 3 should still exist and now be strings
        assert '3' in result['Map'].unique()
        assert 3 not in result['Map'].unique()

    def test_display_name_same_as_raw_value_merges(self, validation_gdf_categorical):
        # Map value 2 into display name '1' which already exists as a raw value
        job_aggregated_categories = [
            {'DisplayName': '1', 'Values': [2]},
        ]

        original = validation_gdf_categorical.copy(deep=True)

        result = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map']
        )

        # Values originally equal to 2 should now map to '1'
        mask_2 = original['Map'] == 2
        assert (result.loc[mask_2, 'Map'] == '1').all()

        # Values originally equal to 1 should remain '1'
        mask_1 = original['Map'] == 1
        assert (result.loc[mask_1, 'Map'] == '1').all()

    def test_multiple_columns_are_mapped_consistently(self, validation_gdf_categorical):
        # Values 1 and 2 should be grouped into class 'A'
        job_aggregated_categories = [
            {'DisplayName': 'A', 'Values': [1, 2]},
        ]

        # Apply aggregation to both 'Map' and 'Val' columns
        result = apply_aggregated_categories(
            validation_gdf_categorical,
            job_aggregated_categories=job_aggregated_categories,
            columns=['Map', 'Val']
        )

        # Check that all values in each column are either 'A' (mapped from 1 and 2)
        # or '3' or '4' (unmapped values converted to strings)
        assert set(result['Map'].unique()) <= {'A', '3', '4'}
        assert set(result['Val'].unique()) <= {'A', '3', '4'}


class TestValidateAndConvertWeightColumn:

    def test_valid_numeric_values(self):
        df = pd.DataFrame({"weight": ["1.2", "3.5", "5.7"]})

        result = convert_weight_column(df, "weight")

        assert result["weight"].dtype == float
        assert result["weight"].tolist() == [1.2, 3.5, 5.7]

    def test_raises_on_invalid_values(self):
        df = pd.DataFrame({"weight": ["1.1", "invalid", "5.3"]})

        with pytest.raises(ClmsVseException, match="Failed to convert weight column"):
            convert_weight_column(df, "weight")
