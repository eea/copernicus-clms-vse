from collections import Counter
from pathlib import Path

import geopandas
import numpy as np
from geopandas.testing import assert_geodataframe_equal
import pandas as pd
from pandas.testing import assert_frame_equal
import pytest
from shapely import Point

from clms_vse.validation.clms_vse_exception import ClmsVseException
import clms_vse.validation.confusion_matrix
from clms_vse.validation.confusion_matrix import (
    apply_aggregated_categories
)
import clms_vse.validation.output_files
from clms_vse.validation.output_files import (
    ConfusionMatrixType,
    coerce_axis_labels_to_int,
    create_accuracy_table_plot,
    create_confusion_matrix_plot,
    create_output_csv,
    create_output_png,
    create_output_files
)
from clms_vse.validation import utils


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
        mock_plot_function = mocker.patch.object(clms_vse.validation.output_files, 'create_confusion_matrix_plot')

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
        mock_plot_function = mocker.patch.object(clms_vse.validation.output_files, 'create_confusion_matrix_plot')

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
        mock_plot_function = mocker.patch.object(clms_vse.validation.output_files, 'create_accuracy_table_plot')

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
        mock_plot_function = mocker.patch.object(clms_vse.validation.output_files, mock_function)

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
