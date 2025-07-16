import pytest

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType
from clms_vse.validation.boundary_check import (
    check_input_files_are_valid,
    check_geometries_are_intersecting_boundary,
    main
)
from clms_vse.validation.clms_vse_exception import ClmsVseException


@pytest.fixture
def boundary_wgs84_filepath(data_folder):
    return data_folder / 'boundary_wgs84.gpkg'


class TestCheckInputFilesAreValid:
    def test_no_error_if_files_are_valid(self, validation_filepath, boundary_filepath):
        check_input_files_are_valid([validation_filepath] * 2, boundary_filepath)

    def test_raises_clms_vse_exception_if_validation_file_does_not_exist(self, boundary_filepath, data_folder):
        validation_filepath = data_folder / 'not_a_file.gpkg'

        with pytest.raises(ClmsVseException) as e:
            check_input_files_are_valid([validation_filepath] * 2, boundary_filepath)

        assert 'Validation file does not exist:' in str(e.value)

    def test_raises_clms_vse_exception_if_boundary_file_does_not_exist(self, validation_filepath, data_folder):
        boundary_filepath = data_folder / 'not_a_file.gpkg'

        with pytest.raises(ClmsVseException) as e:
            check_input_files_are_valid([validation_filepath] * 2, boundary_filepath)

        assert 'Boundary file does not exist:' in str(e.value)

    def test_raises_clms_vse_exception_if_boundary_file_has_multiple_layers(self, validation_filepath, data_folder):
        boundary_filepath = data_folder / 'multiple_layers.gpkg'

        with pytest.raises(ClmsVseException) as e:
            check_input_files_are_valid([validation_filepath] * 2, boundary_filepath)

        assert 'Boundary file contains 2 layers (expected 1): ' in str(e.value)


class TestCheckGeometriesAreIntersectingBoundary:
    def test_no_error_if_geometries_are_within_boundary(self, boundary_filepath, validation_filepath):
        check_geometries_are_intersecting_boundary(validation_filepath, 'validation', boundary_filepath)

    def test_raises_clms_vse_exception_if_geometry_not_within_boundary(self, boundary_filepath,
                                                                       validation_out_of_boundary_filepath):
        with pytest.raises(ClmsVseException) as e:
            check_geometries_are_intersecting_boundary(validation_out_of_boundary_filepath, 'validation',
                                                       boundary_filepath)

        assert 'Validation layer contains 2 geometries that are fully outside the boundaries: ' in str(e.value)

    def test_no_error_for_validation_layer_with_different_projection_to_boundary(self, boundary_filepath,
                                                                                 validation_multiple_layers_filepath):
        check_geometries_are_intersecting_boundary(validation_multiple_layers_filepath, 'doms_validation',
                                                   boundary_filepath)

    def test_no_error_for_polygons_intersecting_boundary(self, boundary_filepath, validation_polygons_filepath):
        check_geometries_are_intersecting_boundary(validation_polygons_filepath, 'validation_polygons',
                                                   boundary_filepath)


class TestMain:
    @staticmethod
    def mock_check_database_connection(*args):
        return True

    def test_returns_true_if_geometries_are_within_boundary(self, boundary_filepath, validation_filepath, monkeypatch):
        def mock_get_job_product_layer_boundary_file(*args):
            return boundary_filepath

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_boundary_file', mock_get_job_product_layer_boundary_file)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)

        assert main(1, 2)

    def test_returns_true_if_all_validation_layers_geometries_are_within_boundary(self, boundary_filepath,
                                                                                  validation_multiple_layers_filepath,
                                                                                  validation_filepath,
                                                                                  monkeypatch):
        def mock_get_job_product_layer_boundary_file(*args):
            return boundary_filepath

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_multiple_layers_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_boundary_file', mock_get_job_product_layer_boundary_file)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)

        assert main(1, 2)

    def test_raises_clms_vse_exception_if_geometry_not_within_boundary(self, boundary_filepath, validation_filepath,
                                                                       validation_out_of_boundary_filepath,
                                                                       monkeypatch):
        def mock_get_job_product_layer_boundary_file(*args):
            return boundary_filepath

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_out_of_boundary_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_boundary_file', mock_get_job_product_layer_boundary_file)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert 'Validation layer contains 2 geometries that are fully outside the boundaries: ' in str(e.value)

    def test_raises_connection_error_cannot_connect_to_database(self):
        with pytest.raises(ConnectionError) as e:
            main(1, 2)

        assert 'Unable to connect to database: ' in str(e.value)

    def test_raises_clms_vse_exception_if_validation_file_does_not_exist(self, boundary_filepath, validation_filepath,
                                                                         data_folder, monkeypatch):
        def mock_get_job_product_layer_boundary_file(*args):
            return boundary_filepath

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: data_folder / 'not_a_file.gpkg'
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_boundary_file', mock_get_job_product_layer_boundary_file)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert 'Validation file does not exist:' in str(e.value)

    def test_raises_clms_vse_exception_if_boundary_file_does_not_exist(self, validation_filepath, data_folder,
                                                                       monkeypatch):
        def mock_get_job_product_layer_boundary_file(*args):
            return data_folder / 'not_a_file.gpkg'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_boundary_file', mock_get_job_product_layer_boundary_file)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert 'Boundary file does not exist:' in str(e.value)

    def test_raises_clms_vse_exception_if_boundary_file_has_multiple_layers(self, validation_filepath, data_folder,
                                                                            monkeypatch):
        def mock_get_job_product_layer_boundary_file(*args):
            return data_folder / 'multiple_layers.gpkg'

        def mock_get_job_validation_files(*args):
            return {
                FileType.BlindValidation: validation_filepath,
                FileType.PlausibilityValidation: validation_filepath
            }

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_boundary_file', mock_get_job_product_layer_boundary_file)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_validation_files', mock_get_job_validation_files)

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert 'Boundary file contains 2 layers (expected 1): ' in str(e.value)
