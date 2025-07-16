from collections import Counter
from pathlib import Path

import geopandas
import pandas as pd
from pandas.testing import assert_series_equal
import pytest
from numpy.polynomial.polynomial import Polynomial
from numpy.testing import assert_allclose
from shapely.geometry import Point

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType
from clms_vse.validation.clms_vse_exception import ClmsVseException
import clms_vse.validation.scatter_plot
from clms_vse.validation.scatter_plot import (
    calculate_r_squared,
    calculate_weighted_linear_regression,
    create_regression_details_table_plot,
    create_scatter_plot,
    main,
    process_validation_data
)
from clms_vse.validation import utils
from clms_vse.validation.validation_scenario import ValidationScenario


@pytest.fixture()
def validation_gdf():
    return geopandas.GeoDataFrame({
        'Map': [1, 20, 30, 16, 24, 18, 60, 48, 90, 65, 74, 80, 30, 36, 95, 5, 14, 26, 58, 47],
        'Val': [5, 16, 28, 20, 30, 20, 60, 40, 85, 68, 75, 86, 10, 45, 100, 0, 12, 25, 60, 52],
        'Weight': [4000] * 5 + [3000] * 5 + [2000] * 5 + [1000] * 5,
        'geometry': [Point(1, 1)] * 20
    })


class TestMain:
    def test_creates_plot_files_and_regression_details_csv(self, mocker, monkeypatch, tmp_path,
                                                           extracted_validation_filepath_continuous):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_continuous
            }

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='TCD21_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='Forest Type (FTY)')
        mock_insert_step_file = mocker.patch.object(ClmsVseRepo, 'insert_step_file')
        mock_insert_step_activity = mocker.patch.object(ClmsVseRepo, 'insert_step_activity')

        # Mock internal path to get local path
        # NOTE: mocking with moto to store DataFrame to CSV results in following error: AttributeError: 'MockRawResponse' object has no attribute 'raw_headers'
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        assert len(list(tmp_path.glob('*'))) == 0
        main(4, 2, scenario='EEA38')
        assert len(list(tmp_path.glob('*'))) == 1

        # Assert insert records to database
        mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                              'OutputPng_4_Blind_EEA38.png')
        mock_insert_step_file.assert_any_call(2, FileType.OutputCsv, mocker.ANY,
                                              'OutputCsv_4_Blind_EEA38_RegressionDetails.csv')
        mock_insert_step_file.assert_any_call(2, FileType.OutputPng, mocker.ANY,
                                              'OutputPng_4_Blind_EEA38_RegressionDetails.png')
        mock_insert_step_activity.assert_called_once_with(2, ActivityType.ObjectCreated,
                                                          f'3 files created: 1 CSV, 2 PNG')

    def test_raises_clms_vse_exception_if_excluded_values_not_defined_for_product_layer(self, monkeypatch, mocker,
                                                                                        extracted_validation_filepath_continuous):
        def mock_get_job_extracted_validation_files(*args):
            return {
                FileType.ExtractedBlindValidation: extracted_validation_filepath_continuous
            }

        mocker.patch.object(ClmsVseRepo, 'check_database_connection', return_value=True)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_extracted_validation_files', mock_get_job_extracted_validation_files)
        mocker.patch.object(ClmsVseRepo, 'get_job_validation_value_column', return_value='CLC18_Val')
        mocker.patch.object(ClmsVseRepo, 'get_job_product_layer_name', return_value='N2K Status')

        with pytest.raises(ClmsVseException) as e:
            main(4, 2, scenario='EEA38')

        assert 'Excluded values not defined for product layer: N2K Status' in str(e.value)


class TestProcessValidationData:
    def test_generates_scatter_plot(self, mocker, monkeypatch, tmp_path, validation_gdf):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method
        mock_scatter_plot = mocker.patch.object(clms_vse.validation.scatter_plot, 'create_scatter_plot')

        process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38, validation_gdf, 'Val', 'Weight',
                                'EEA38', 'Test', Counter())

        mock_scatter_plot.assert_called_once_with(validation_gdf, 'Val', 'Map', 'Weight', mocker.ANY, mocker.ANY,
                                                  mocker.ANY, 'Test')

    def test_returns_correct_regression_details_series(self, mocker, monkeypatch, tmp_path, validation_gdf):
        clms_vse_repo = mocker.Mock()

        # Mock internal path to get local path
        def mock_get_internal_data_s3_path(key):
            return tmp_path / key

        monkeypatch.setattr(utils, 'get_internal_data_s3_path', mock_get_internal_data_s3_path)
        mocker.patch.object(Path, 'upload_from', create=True)  # Mock upload from as Path doesn't have this method

        expected = pd.Series(
            [20, 0.9533991589807065, 0.9863690648884545, 0.10228746732245497],
            index=['n', 'r_squared', 'slope', 'intercept'],
            name='EEA38'
        )

        actual = process_validation_data(clms_vse_repo, 4, 2, 'Blind', ValidationScenario.EEA38, validation_gdf, 'Val',
                                         'Weight', 'EEA38', 'Test', Counter())

        assert_series_equal(actual, expected)


class TestCalculateWeightedLinearRegression:
    def test_returns_correct_numpy_polynomial(self, validation_gdf):
        # NOTE: coefficients before conversion
        expected = Polynomial([49.42074071, 49.31845324], domain=[0, 100])

        actual = calculate_weighted_linear_regression(validation_gdf, 'Val', 'Map', 'Weight')

        assert_allclose(actual.coef, expected.coef)
        assert_allclose(actual.domain, expected.domain)
        assert_allclose(actual.window, expected.window)


class TestCalculateRSquared:
    def test_returns_correct_r_squared(self, validation_gdf):
        expected = 0.9533991589855437

        regression_poly = Polynomial([49.42074071, 49.31845324], [0., 100.])

        actual = calculate_r_squared(validation_gdf, 'Val', 'Map', 'Weight', regression_poly)

        assert actual == expected


class TestCreateScatterPlot:
    def test_creates_scatter_plot(self, validation_gdf, tmp_path):
        regression_poly = Polynomial([49.42074071, 49.31845324], [0., 100.])

        filepath = tmp_path / 'scatter_plot.png'

        create_scatter_plot(validation_gdf, 'Val', 'Map', 'Weight', regression_poly, 0.9533991589855437, filepath,
                            'Tree Cover Density (TCD) - FR01')

        assert filepath.is_file()


class TestCreateRegressionDetailsTablePlot:
    def test_creates_regression_details_table_plot(self, tmp_path):
        regression_details_df = pd.DataFrame({
            'n': [20, 400, 1021, 206],
            'r_squared': [0.953354, 0.856441, 0.876425, 0.964776],
            'slope': [0.986342, 0.962335, 0.950143, 0.996486],
            'intercept': [0.102214, 0.202448, 0.052483, 0.120142]
        }, index=['FR01', 'DE92', 'ES43', 'SK02'])

        filepath = tmp_path / 'regression_details.png'

        create_regression_details_table_plot(regression_details_df, filepath, 'Tree Cover Density (TCD) - VA')

        assert filepath.is_file()
