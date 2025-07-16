"""
Calculate SHA256 checksum for product layer zip
Verify against QC tool checksum
If no QC tool output in database, check is skipped
"""
import functools
import hashlib
import json
from pathlib import Path

from cloudpathlib import CloudPath
from logzero import logger

from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.validation import utils
from clms_vse.validation.clms_vse_exception import ClmsVseException

# NOTE: Defined with same values as EEA Copernicus QC tool,
#       see https://github.com/eea/copernicus_quality_tools/blob/master/src/qc_tool/common.py#L42
HASH_ALGORITHM = 'sha256'
HASH_BUFFER_SIZE = 1024 ** 2


def main(job_id: int, step_id: int) -> tuple[bool, None | str]:
    logger.info("--- Verify product layer checksum ---")

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    # Get QC tool output from database
    logger.info("Getting EEA Copernicus QC tool output from database")
    qc_tool_output_filepath = clms_vse_repo.get_job_qc_tool_output(job_id)

    if qc_tool_output_filepath is None:
        # No QC tool output supplied, skipping the check
        message = 'Skipping check as no QC tool output supplied'
        logger.info(message)
        return False, message

    # Check supplied QC tool output exists
    check_qc_tool_output_exists(qc_tool_output_filepath)

    logger.info("Getting QC tool checksum")
    qc_tool_checksum = get_qc_tool_output_checksum(qc_tool_output_filepath)

    if qc_tool_checksum is None:
        # Report checksum is null, skipping the check
        message = 'Skipping check as QC tool checksum is null'
        logger.info(message)
        return False, message

    # Get product layer zip
    logger.info("Retrieving product layer dataset details from database")
    product_layer_dataset_access = clms_vse_repo.get_job_product_layer_dataset_access_details(job_id)
    product_layer_dataset_container = utils.get_product_layer_container(product_layer_dataset_access)

    if not product_layer_dataset_access.is_product_layer_data_compressed:
        # NOTE: currently not implemented as checksum is not calculated for non-compressed data in QC tool, so previous
        #       check should have been enough
        raise ClmsVseException("Checksum calculation not implemented on non-compressed product layer dataset")

    logger.info("Getting product layer dataset zip from bucket")
    product_layer_dataset_zip = utils.get_product_layer_dataset_zip(product_layer_dataset_container)

    # Calculate zip checksum
    logger.info("Calculating product layer dataset checksum")
    checksum = calculate_checksum(product_layer_dataset_zip)

    if checksum != qc_tool_checksum:
        raise ClmsVseException(f"Checksum does not match QC tool checksum")

    logger.info("Checksum matches QC tool checksum")
    logger.info("--- End ---")

    return True, None


def check_qc_tool_output_exists(qc_tool_output_filepath: CloudPath | Path):
    """
    Check whether the QC tool output exists
    """
    if not qc_tool_output_filepath.is_file():
        raise ClmsVseException(f"QC tool output file does not exist: {qc_tool_output_filepath}")


def calculate_checksum(product_layer_dataset_zip: CloudPath | Path) -> str:
    """
    Calculate the checksum as done in the EEA Copernicus QC tool
    See https://github.com/eea/copernicus_quality_tools/blob/master/src/qc_tool/worker/dispatch.py#L45
    """
    # Initialise hash object for algorithm
    h = hashlib.new(HASH_ALGORITHM)

    # Iterate through zip file and update hash object
    with open(product_layer_dataset_zip, 'rb') as f:
        for buf in iter(functools.partial(f.read, HASH_BUFFER_SIZE), b''):
            h.update(buf)

    return h.hexdigest()


def get_qc_tool_output_checksum(qc_tool_output: CloudPath | Path) -> str:
    """
    Get EEA Copernicus QC tool checksum from tool JSON output
    """
    # Load JSON dict from file
    json_dict = json.loads(qc_tool_output.read_text())

    # Read hash from dictionary
    checksum = json_dict['hash']

    return checksum
