from docx import Document as create_document
from docx.document import Document
import numpy as np
import pandas as pd
from pandas._testing import assert_frame_equal
import pytest

from clms_vse.validation.confusion_matrix_type import ConfusionMatrixType
from clms_vse.repo.file_type import FileType
from clms_vse.validation.docx_generation import (
    append_scenario_group_dfs,
    create_figure_document,
    convert_dataframe_to_docx,
    extend_blind_plausibility_dfs,
    format_dataframe_for_docx,
    merge_documents,
    style_docx_accuracy,
    style_docx_confusion_matrix
)
from clms_vse.validation.validation_scenario import ValidationScenario


@pytest.fixture
def accuracy_df():
    accuracy_df = pd.DataFrame({
        'user_accuracy': [0.741935, 0.574468, 0.5, 0.7],
        'user_accuracy_margin_of_error': [0.3225023545082061, 0.24457320459067758, 0.4216194088581856,
                                          0.2992452104879875],
        'producer_accuracy': [0.657143, 0.794118, 0.3, 0.636364],
        'producer_accuracy_margin_of_error': [0.28951178619646334, 0.2284339105073725, 0.29480521953769184,
                                              0.31806815607392025],
        'f1_score': [0.69697, 0.666667, 0.375, 0.666667]
    }, index=pd.Series([1, 2, 3, 4], dtype='object', name='Map'))

    return accuracy_df


@pytest.fixture
def count_confusion_matrix_df():
    count_confusion_matrix_df = pd.DataFrame({
        1: [6, 4, 0, 0, 10, 0.60, 0.75],
        2: [1, 9, 1, 1, 12, 0.75, 0.5625],
        3: [1, 3, 3, 2, 9, 0.3333, 0.5],
        4: [0, 0, 2, 7, 9, 0.7777, 0.7],
        'Total': [8, 16, 6, 10, 40, np.nan, np.nan]
    }, index=pd.Series([1, 2, 3, 4, 'Total', 'producer_accuracy', 'user_accuracy'], name='Map'))

    return count_confusion_matrix_df


@pytest.fixture
def weighted_confusion_matrix_df():
    weighted_confusion_matrix_df = pd.DataFrame({
        1: [23000., 12000., np.nan, np.nan, 35000., 0.6571, 0.7419],
        2: [4000., 27000., 2000., 1000., 34000., 0.7941, 0.5745],
        3: [4000., 8000., 6000., 2000., 20000., 0.3, 0.5],
        4: [np.nan, np.nan, 4000., 7000., 11000., 0.6364, 0.7],
        'Total': [31000., 47000., 12000., 10000., 100000., np.nan, np.nan]
    }, index=pd.Series([1, 2, 3, 4, 'Total', 'producer_accuracy', 'user_accuracy'], name='Map'))

    return weighted_confusion_matrix_df


@pytest.fixture
def gramd_confusion_matrix_df():
    gramd_confusion_matrix_df = pd.DataFrame({
        0: [3, 0, 0, 0, 0, 3],
        1: [2, 3, 2, 5, 3, 15],
        2: [0, 0, 2, 5, 3, 10],
        3: [0, 0, 0, 2, 3, 5],
        4: [0, 0, 0, 0, 2, 2],
        '253: no grassland': [2, 0, 0, 0, 0, 2],
        'Total': [7, 3, 4, 12, 11, 37]
    }, index=pd.Series([0, 1, 2, 3, 4, 'Total'], name='Mowing events'))
    gramd_confusion_matrix_df = gramd_confusion_matrix_df.astype('Int64')
    return gramd_confusion_matrix_df


@pytest.fixture
def gramd_agreement_table_df():
    gramd_agreement_table_df = pd.DataFrame({
        'Total mowing dates': [4, 12, 9, 12, 37],
        'Mowing dates confirmed': [3, 10, 8, 11, 32],
        'Agreement [%]': [0.75, 0.83333, 0.88889, 0.91667, 0.86486]
    }, index=pd.Series([1, 2, 3, 4, 'Total'], name='Mowing events'))
    return gramd_agreement_table_df


@pytest.fixture
def table_document():
    table_document = create_document()
    table_document.add_heading('Sample document', level=1)

    # Add a basic table
    table = table_document.add_table(rows=3, cols=3)
    table_data = [
        ['Header 1', 'Header 2', 'Header 3'],
        ['Cell 1', 'Cell 2', 'Cell 3'],
        ['Cell 4', 'Cell 5', 'Cell 6']
    ]

    # Fill document with placeholder text
    for i, row in enumerate(table_data):
        for j, cell in enumerate(row):
            table.cell(i, j).text = cell

    return table_document


class TestCreateFigureDocument:
    @pytest.mark.parametrize('validation_scenario', [ValidationScenario.EEA38, ValidationScenario.BGR])
    def test_creates_accuracy_table_figure_document(self, validation_scenario, accuracy_df, tmp_path):
        # Arrange
        report_tables = {FileType.ExtractedBlindValidation.value: accuracy_df}
        validation_type = validation_scenario.value

        # Act
        actual = create_figure_document(report_tables, ValidationScenario.EEA38, validation_type,
                                        ConfusionMatrixType.Accuracy, None, str(tmp_path))

        # Assert
        assert isinstance(actual, Document)


class TestFormatDataframeForDocx:
    def test_format_accuracy_dataframe_for_docx(self, accuracy_df):
        # arrange
        expected = pd.DataFrame({
            'Product Class': [1, 2, 3, 4],
            'UA [%]': [74.2, 57.4, 50, 70],
            'UA MoE [%]': [32.3, 24.5, 42.2, 29.9],
            'PA [%]': [65.7, 79.4, 30, 63.6],
            'PA MoE [%]': [29, 22.8, 29.5, 31.8],
            'F1 Score [%]': [69.7, 66.7, 37.5, 66.7]
        }, index=pd.Series([0, 1, 2, 3], dtype='int64'))

        # act
        actual = format_dataframe_for_docx(accuracy_df, ConfusionMatrixType.Accuracy)

        # assert
        assert_frame_equal(expected, actual, check_dtype=False)

    def test_format_count_confusion_matrix_dataframe_for_docx(self, count_confusion_matrix_df):
        # arrange
        expected = pd.DataFrame({
            'Product Class': [1, 2, 3, 4, 'Total', 'PA [%]'],
            1: [6, 4, 0, 0, 10, 60],
            2: [1, 9, 1, 1, 12, 75],
            3: [1, 3, 3, 2, 9, 33.3],
            4: [0, 0, 2, 7, 9, 77.8],
            'Total': [8, 16, 6, 10, 40, np.nan],
            'UA [%]': [75, 56.2, 50, 70, np.nan, np.nan]
        }, index=pd.Series([0, 1, 2, 3, 4, 5], name=None))

        # act
        actual = format_dataframe_for_docx(count_confusion_matrix_df, ConfusionMatrixType.Count)

        # assert
        assert_frame_equal(expected, actual, check_dtype=False)

    def test_format_weighted_confusion_matrix_dataframe_for_docx(self, weighted_confusion_matrix_df):
        # arrange
        expected = pd.DataFrame({
            'Product Class': [1, 2, 3, 4, 'Total', 'PA [%]'],
            1: [23000., 12000., np.nan, np.nan, 35000., 65.7],
            2: [4000., 27000., 2000., 1000., 34000., 79.4],
            3: [4000., 8000., 6000., 2000., 20000., 30],
            4: [np.nan, np.nan, 4000., 7000., 11000., 63.6],
            'Total': [31000., 47000., 12000., 10000., 100000., np.nan],
            'UA [%]': [74.2, 57.4, 50, 70, np.nan, np.nan]
        }, index=pd.Series([0, 1, 2, 3, 4, 5], name=None))

        # act
        actual = format_dataframe_for_docx(weighted_confusion_matrix_df, ConfusionMatrixType.Weighted)

        # assert
        assert_frame_equal(expected, actual, check_dtype=False)


class TestExtendBlindPlausibilityDfs:
    def test_creates_extended_dataframe_with_one_scenario(self, accuracy_df):
        # Arrange
        df_dict = {'Blind': accuracy_df}
        expected = accuracy_df

        # Act
        actual = extend_blind_plausibility_dfs(df_dict)

        # Assert
        assert_frame_equal(expected, actual)

    def test_creates_extended_dataframe_with_two_scenarios(self, accuracy_df):
        # Arrange
        blind_df = accuracy_df.copy(deep=True)
        plausibility_df = accuracy_df.copy(deep=True)
        df_dict = {'Blind': blind_df, 'Plausibility': plausibility_df}

        for key, df in df_dict.items():
            df.index.name = 'Map'
            df.reset_index(inplace=True)

        expected = pd.DataFrame({
            'Map': [1, 2, 3, 4],
            'user_accuracy': [0.741935, 0.574468, 0.5, 0.7],
            'user_accuracy_margin_of_error': [0.3225023545082061, 0.24457320459067758, 0.4216194088581856,
                                              0.2992452104879875],
            'producer_accuracy': [0.657143, 0.794118, 0.3, 0.636364],
            'producer_accuracy_margin_of_error': [0.28951178619646334, 0.2284339105073725, 0.29480521953769184,
                                                  0.31806815607392025],
            'f1_score': [0.69697, 0.666667, 0.375, 0.666667],
            'user_accuracy_plausibility': [0.741935, 0.574468, 0.5, 0.7],
            'user_accuracy_margin_of_error_plausibility': [0.3225023545082061, 0.24457320459067758, 0.4216194088581856,
                                                           0.2992452104879875],
            'producer_accuracy_plausibility': [0.657143, 0.794118, 0.3, 0.636364],
            'producer_accuracy_margin_of_error_plausibility': [0.28951178619646334, 0.2284339105073725,
                                                               0.29480521953769184, 0.31806815607392025],
            'f1_score_plausibility': [0.69697, 0.666667, 0.375, 0.666667]
        })

        expected.rename(columns={
            'user_accuracy_plausibility': 'user_accuracy',
            'user_accuracy_margin_of_error_plausibility': 'user_accuracy_margin_of_error',
            'producer_accuracy_plausibility': 'producer_accuracy',
            'producer_accuracy_margin_of_error_plausibility': 'producer_accuracy_margin_of_error',
            'f1_score_plausibility': 'f1_score'
        }, inplace=True)

        # Act
        actual = extend_blind_plausibility_dfs(df_dict)

        # Assert
        assert_frame_equal(expected, actual)


class TestAppendScenarioGroupDfs:
    def test_creates_appended_dataframe_with_one_scenario(self, accuracy_df):
        # Arrange
        accuracy_df_copy = accuracy_df.copy(deep=True)
        df_dict = {'ALP': accuracy_df_copy}

        expected = pd.DataFrame({
            'BGR': ['ALP', 'ALP', 'ALP', 'ALP'],
            'user_accuracy': [0.741935, 0.574468, 0.5, 0.7],
            'user_accuracy_margin_of_error': [0.3225023545082061, 0.24457320459067758, 0.4216194088581856,
                                              0.2992452104879875],
            'producer_accuracy': [0.657143, 0.794118, 0.3, 0.636364],
            'producer_accuracy_margin_of_error': [0.28951178619646334, 0.2284339105073725, 0.29480521953769184,
                                                  0.31806815607392025],
            'f1_score': [0.69697, 0.666667, 0.375, 0.666667]
        }, index=pd.Series([1, 2, 3, 4], dtype='int64', name='Map'))

        # Act
        actual = append_scenario_group_dfs(df_dict, ValidationScenario.BGR, ConfusionMatrixType.Accuracy)

        # Assert
        assert_frame_equal(expected, actual)

    def test_creates_appended_dataframe_with_several_scenarios(self, accuracy_df):
        # Arrange
        df_dict = {
            'ALP': accuracy_df.copy(deep=True),
            'ATL': accuracy_df.copy(deep=True),
            'CON': accuracy_df.copy(deep=True)
        }

        expected = pd.DataFrame({
            'BGR': ['ALP', 'ALP', 'ALP', 'ALP', 'ATL', 'ATL', 'ATL', 'ATL', 'CON', 'CON', 'CON', 'CON'],
            'user_accuracy': [0.741935, 0.574468, 0.5, 0.7, 0.741935, 0.574468, 0.5, 0.7, 0.741935, 0.574468, 0.5, 0.7],
            'user_accuracy_margin_of_error': [0.3225023545082061, 0.24457320459067758, 0.4216194088581856, 0.2992452104879875,
                                              0.3225023545082061, 0.24457320459067758, 0.4216194088581856, 0.2992452104879875,
                                              0.3225023545082061, 0.24457320459067758, 0.4216194088581856, 0.2992452104879875],
            'producer_accuracy': [0.657143, 0.794118, 0.3, 0.636364, 0.657143, 0.794118, 0.3, 0.636364, 0.657143, 0.794118, 0.3, 0.636364],
            'producer_accuracy_margin_of_error': [0.28951178619646334, 0.2284339105073725, 0.29480521953769184, 0.31806815607392025,
                                                  0.28951178619646334, 0.2284339105073725, 0.29480521953769184, 0.31806815607392025,
                                                  0.28951178619646334, 0.2284339105073725, 0.29480521953769184, 0.31806815607392025],
            'f1_score': [0.69697, 0.666667, 0.375, 0.666667, 0.69697, 0.666667, 0.375, 0.666667, 0.69697, 0.666667, 0.375, 0.666667]
        }, index=pd.Series([1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4], dtype='int64', name='Map'))

        # Act
        actual = append_scenario_group_dfs(df_dict, ValidationScenario.BGR, ConfusionMatrixType.Accuracy)

        # Assert
        assert_frame_equal(expected, actual)


class TestConvertDataframeToDocx:
    def test_converts_accuracy_dataframe_to_docx_if_template_supplied(self, accuracy_df, tmp_path, mocker,
                                                                      extracted_report_style_template_filepath):
        # Arrange
        output_path = tmp_path / 'accuracy_docx'

        # Act
        convert_dataframe_to_docx(accuracy_df, 'test', str(output_path), str(tmp_path), extracted_report_style_template_filepath)

        # Assert
        assert output_path.is_file()

    def test_converts_count_confusion_matrix_dataframe_to_docx_if_template_supplied(self, count_confusion_matrix_df, tmp_path, mocker,
                                                                              extracted_report_style_template_filepath):
        # Arrange
        output_path = tmp_path / 'count_confusion_matrix_docx'

        # Act
        convert_dataframe_to_docx(count_confusion_matrix_df, 'test', str(output_path), str(tmp_path), extracted_report_style_template_filepath)

        # Assert
        assert output_path.is_file()

    def test_converts_weighted_confusion_matrix_dataframe_to_docx_if_template_supplied(self, weighted_confusion_matrix_df, tmp_path, mocker,
                                                                                       extracted_report_style_template_filepath):
        # Arrange
        output_path = tmp_path / 'count_weighted_matrix_docx'

        # Act
        convert_dataframe_to_docx(weighted_confusion_matrix_df, 'test', str(output_path), str(tmp_path), extracted_report_style_template_filepath)

        # Assert
        assert output_path.is_file()

    def test_converts_dataframe_to_docx_if_no_template_supplied(self, accuracy_df, tmp_path):
        # Arrange
        output_path = tmp_path / 'accuracy_docx'

        # Act
        convert_dataframe_to_docx(accuracy_df, 'test', str(output_path), str(tmp_path), None)

        # Assert
        assert output_path.is_file()


class TestStyleDocxAccuracy:
    def test_creates_styled_docx_accuracy_table(self, table_document):
        # Act
        styled_document = style_docx_accuracy(table_document, ['Blind', 'Plausibility'], ValidationScenario.EEA38)

        # Assert
        assert isinstance(styled_document, Document)


class TestStyleDocxCount:
    def test_creates_styled_docx_count_confusion_matrix(self, table_document):
        # Act
        styled_document = style_docx_confusion_matrix(table_document, ['Blind', 'Plausibility'], ValidationScenario.EEA38, ConfusionMatrixType.Count)

        # Assert
        assert isinstance(styled_document, Document)


    def test_creates_styled_docx_weighted_confusion_matrix(self, table_document):
        # Act
        styled_document = style_docx_confusion_matrix(table_document, ['Blind', 'Plausibility'], ValidationScenario.EEA38, ConfusionMatrixType.Weighted)

        # Assert
        assert isinstance(styled_document, Document)


class TestMergeDocuments:
    def test_merges_documents_if_one_docx_file_supplied(self, table_document):
        # Arrange
        documents_to_merge = [table_document]

        # Act
        merged_document = merge_documents(documents_to_merge)

        # Assert
        assert merged_document == table_document

    def test_merges_documents_if_several_docx_files_supplied(self, table_document):
        # Arrange
        documents_to_merge = [table_document] * 3

        # Act
        merged_document = merge_documents(documents_to_merge)

        # Assert
        assert len(merged_document.sections) == 3
