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
