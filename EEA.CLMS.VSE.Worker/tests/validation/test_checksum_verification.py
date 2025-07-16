import boto3
from cloudpathlib import AnyPath
from logzero import logger
from moto import mock_aws
import pandas as pd
import pytest

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.validation.checksum_verification import (
    main,
    calculate_checksum,
    check_qc_tool_output_exists,
    get_qc_tool_output_checksum
)
from clms_vse.validation.clms_vse_exception import ClmsVseException


@pytest.fixture
def qc_tool_json(data_folder):
    return data_folder / 'report.json'


class TestMain:
    @staticmethod
    def mock_check_database_connection(*args):
        return True

    def test_returns_false_and_comment_if_no_qc_tool_output(self, monkeypatch):
        def mock_get_job_qc_tool_output(*args):
            return None

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_qc_tool_output', mock_get_job_qc_tool_output)

        actual_bool, actual_comment = main(1, 2)

        assert not actual_bool
        assert actual_comment == 'Skipping check as no QC tool output supplied'

    def test_returns_false_and_comment_if_checksum_is_null_in_qc_tool_output(self, monkeypatch, data_folder):
        def mock_get_job_qc_tool_output(*args):
            return data_folder / 'report_null_checksum.json'

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_qc_tool_output', mock_get_job_qc_tool_output)

        actual_bool, actual_comment = main(1, 2)

        assert not actual_bool
        assert actual_comment == 'Skipping check as QC tool checksum is null'

    def test_raises_clms_vse_exception_if_product_layer_dataset_is_not_compressed(self, monkeypatch, qc_tool_json,
                                                                                  caplog):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': False,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
            })

        def mock_get_job_qc_tool_output(*args):
            return qc_tool_json

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_qc_tool_output', mock_get_job_qc_tool_output)

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        with pytest.raises(ClmsVseException) as e:
            main(1, 2)

        assert 'Checksum calculation not implemented on non-compressed product layer dataset' in str(e.value)

    def test_returns_true_for_zip_in_internal_storage_and_checksums_matching(self, boundary_filepath,
                                                                             validation_filepath, monkeypatch,
                                                                             qc_tool_json, product_layer_dataset_zip,
                                                                             caplog,
                                                                             internal_product_layer_bucket_name):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
            })

        def mock_get_job_qc_tool_output(*args):
            return qc_tool_json

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_qc_tool_output', mock_get_job_qc_tool_output)

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        with mock_aws():
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_product_layer_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(internal_product_layer_bucket_name).upload_file(product_layer_dataset_zip, 'product_layer_raster.zip')

            assert main(1, 2)
            assert 'Checksum matches QC tool checksum' in caplog.text

    def test_raises_clms_vse_exception_if_checksums_are_not_matching(self, boundary_filepath, validation_filepath,
                                                                     monkeypatch, data_folder,
                                                                     product_layer_dataset_zip,
                                                                     internal_product_layer_bucket_name):
        def mock_get_job_product_layer_dataset_access_details(*args):
            return pd.Series({
                'is_product_layer_data_compressed': True,
                'is_using_internal_vse_service': True,
                'product_layer_dataset_path': '',
            })

        def mock_get_job_qc_tool_output(*args):
            return data_folder / 'report_incorrect_checksum.json'

        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_product_layer_dataset_access_details', mock_get_job_product_layer_dataset_access_details)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_qc_tool_output', mock_get_job_qc_tool_output)

        with mock_aws(), pytest.raises(ClmsVseException) as e:
            # Create mock bucket and copy file to it
            boto3.client('s3').create_bucket(Bucket=internal_product_layer_bucket_name)
            s3 = boto3.resource('s3')
            s3.Bucket(internal_product_layer_bucket_name).upload_file(product_layer_dataset_zip, 'product_layer_raster.zip')

            main(1, 2)

        assert f"Checksum does not match QC tool checksum" in str(e.value)


class TestCheckQcToolOutputExists:
    def test_no_error_if_qc_tool_output_file_exists(self, qc_tool_json):
        check_qc_tool_output_exists(qc_tool_json)

    def test_raises_clms_vse_exception_if_qc_tool_output_file_does_not_exist(self, data_folder):
        with pytest.raises(ClmsVseException) as e:
            check_qc_tool_output_exists(data_folder / 'not_a_file.json')

        assert str(e.value).startswith('QC tool output file does not exist:')


class TestCalculateChecksum:
    def test_returns_expected_checksum(self, product_layer_dataset_zip):
        expected_checksum = '7e667aa57049598ecd5cc55b12081c18a4bdf6c19b1940c95a3e204d92193199'

        actual_checksum = calculate_checksum(AnyPath(product_layer_dataset_zip))

        assert actual_checksum == expected_checksum


class TestGetQCToolOutputChecksum:
    def test_returns_checksum_from_json_file(self, qc_tool_json):
        expected_checksum = '7e667aa57049598ecd5cc55b12081c18a4bdf6c19b1940c95a3e204d92193199'

        actual_checksum = get_qc_tool_output_checksum(qc_tool_json)

        assert actual_checksum == expected_checksum
