from cloudpathlib import CloudPath
import pandas as pd
import pytest

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType
from clms_vse.validation.clms_vse_exception import ClmsVseException


class TestGetJobProductLayerBoundaryFile:
    def test_raises_runtime_error_if_no_boundary_file_found(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame(columns=['internal_filename'])

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ClmsVseException) as e:
            clms_vse_repo.get_job_product_layer_boundary_file(1)

        assert 'No product layer boundary file has been found for job ID: 1' in str(e.value)

    @pytest.mark.parametrize('num_files', [2, 5, 10])
    def test_raises_runtime_error_if_multiple_boundary_files_found(self, num_files, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({'internal_filename': ['test'] * num_files})

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ClmsVseException) as e:
            clms_vse_repo.get_job_product_layer_boundary_file(1)

        assert 'Multiple boundary files have been found for job ID: 1' in str(e.value)

    def test_returns_single_boundary_filepath(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({'internal_filename': ['test']})

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()
        actual = clms_vse_repo.get_job_product_layer_boundary_file(1)

        expected = CloudPath(f's3://internal_bucket/test')

        assert actual == expected


class TestGetJobValidationFiles:
    def test_raises_runtime_error_if_no_validation_files_found(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame(columns=['internal_filename'])

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ClmsVseException) as e:
            clms_vse_repo.get_job_validation_files(1)

        assert 'No validation files found for job ID: 1' in str(e.value)

    @pytest.mark.parametrize('num_files', [3, 5, 10])
    def test_raises_runtime_error_if_more_than_two_files_found(self, num_files, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({'internal_filename': ['test'] * num_files})

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ClmsVseException) as e:
            clms_vse_repo.get_job_validation_files(1)

        assert 'More than two validation files found for job ID: 1' in str(e.value)

    def test_returns_validation_filepaths(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({
                'file_type': [FileType.BlindValidation, FileType.PlausibilityValidation],
                'internal_filename': ['test_1', 'test_2']
            })

        expected = {
            FileType.BlindValidation: CloudPath('s3://internal_bucket/test_1'),
            FileType.PlausibilityValidation: CloudPath('s3://internal_bucket/test_2')
        }

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()
        actual = clms_vse_repo.get_job_validation_files(1)

        assert actual == expected


class TestGetJobQcToolOutput:
    def test_returns_none_if_no_qc_tool_output(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({'internal_filename': []})

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()
        actual = clms_vse_repo.get_job_qc_tool_output(1)

        assert actual is None

    def test_raises_runtime_error_if_multiple_qc_tool_outputs(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({'internal_filename': ['test_1', 'test_2']})

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ClmsVseException) as e:
            clms_vse_repo.get_job_qc_tool_output(1)

        assert 'Multiple QC tool outputs found for job ID: 1' in str(e.value)

    def test_returns_filename_if_single_qc_tool_output(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame({'internal_filename': ['test_1']})

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()
        actual = clms_vse_repo.get_job_qc_tool_output(1)

        expected = CloudPath('s3://internal_bucket/test_1')

        assert actual == expected


class TestGetJobBinBoundaries:
    def test_returns_bin_boundaries_if_present(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([[[1, 5, 10]]])  # single row, single column

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()
        actual = clms_vse_repo.get_job_bin_boundaries(1)

        assert actual == [1, 5, 10]

    def test_returns_none_if_bin_boundaries_are_null(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([[None]])

        monkeypatch.setattr(ClmsVseRepo, 'execute_select', mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        actual = clms_vse_repo.get_job_bin_boundaries(1)

        assert actual is None


class TestGetJobAggregatedCategories:
    def test_raises_runtime_error_if_no_validation_job_found(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame(columns=["aggregated_categories"])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(RuntimeError) as e:
            clms_vse_repo.get_job_aggregated_categories(1)

        assert "No validation_job found with id 1" in str(e.value)

    def test_returns_empty_list_if_aggregated_categories_is_none(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([{"aggregated_categories": None}])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        result = clms_vse_repo.get_job_aggregated_categories(1)

        assert result == []

    def test_raises_value_error_if_display_name_missing(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([{
                "aggregated_categories": [
                    {"Values": [1, 2, 3]}
                ]
            }])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ValueError) as e:
            clms_vse_repo.get_job_aggregated_categories(1)

        assert "Aggregated category at index 0 must contain DisplayName and Values" in str(e.value)

    def test_raises_value_error_if_values_missing(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([{
                "aggregated_categories": [
                    {"DisplayName": "Test 1"}
                ]
            }])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ValueError) as e:
            clms_vse_repo.get_job_aggregated_categories(1)

        assert "Aggregated category at index 0 must contain DisplayName and Values" in str(e.value)

    def test_raises_value_error_if_values_is_not_a_list(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([{
                "aggregated_categories": [
                    {"DisplayName": "Test 1", "Values": "1,2,3"},
                ]
            }])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(ValueError) as e:
            clms_vse_repo.get_job_aggregated_categories(1)

        assert "Values for aggregated category 'Test 1' must be a list" in str(e.value)

    def test_returns_categories_if_valid(self, monkeypatch):
        categories = [
            {"DisplayName": "Test 1", "Values": ["1", "2"]},
            {"DisplayName": "Test 2", "Values": ["3"]}
        ]

        def mock_execute_select(*args):
            return pd.DataFrame([{"aggregated_categories": categories}])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        result = clms_vse_repo.get_job_aggregated_categories(123)

        assert result == categories


class TestGetJobValidationMapFieldName:
    def test_returns_map_column_if_found(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame([{"map_column": "code_2018"}])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        result = clms_vse_repo.get_job_validation_map_field_name(123)

        assert result == "code_2018"

    def test_raises_index_error_if_no_result_found(self, monkeypatch):
        def mock_execute_select(*args):
            return pd.DataFrame(columns=["map_column"])

        monkeypatch.setattr(ClmsVseRepo, "execute_select", mock_execute_select)

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(IndexError):
            clms_vse_repo.get_job_validation_map_field_name(123)
