import datetime
import os

from cloudpathlib import CloudPath
import pandas as pd

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.db_repo import DbRepo
from clms_vse.repo.estimator_method import EstimatorMethod
from clms_vse.repo.file_type import FileType
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.repo.status import Status
from clms_vse.validation import utils
from clms_vse.validation.clms_vse_exception import ClmsVseException


class ClmsVseRepo(DbRepo):
    def __init__(self):
        """
        Initialise a new database repository for the CLMS VSE schema
        """
        host = os.environ['PGHOST']
        database = os.environ['POSTGRES_DB']
        user = os.environ['POSTGRES_USER']
        password = os.environ['POSTGRES_PASSWORD']
        port = int(os.environ['PGPORT'])

        super(ClmsVseRepo, self).__init__(host, database, user, password, schema='public', port=port)

    def get_module_versions(self) -> list[int]:
        """
        Get all versions of the CLMS VSE module
        """
        query = """
            SELECT
                version
            
            FROM validation_module
        """
        results = self.execute_select(query)

        if not results.empty:
            return results['version'].to_list()
        else:
            return []

    def get_module_latest_version(self) -> tuple[int, str] | tuple[None, None]:
        """
        Get hash for the latest version of the module
        """
        query = """
            SELECT
                version, 
                hash

            FROM validation_module
            
            ORDER BY validation_module_id DESC
            
            LIMIT 1
        """
        results = self.execute_select(query)

        if not results.empty:
            row = results.iloc[0]
            return row.version, row.hash
        else:
            return None, None

    def insert_new_module_version(self, version: str, version_hash: str):
        """
        Insert new version and hash of the module
        """
        query = """
            INSERT INTO validation_module (version, hash)
                VALUES (%s, %s)
        """
        values = (version, version_hash)
        self.execute_command(query, values)

    def get_job_status(self, job_id: int) -> Status:
        """
        Get status for specified job ID
        """
        query = """
            SELECT
                job_status

            FROM validation_job

            WHERE validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return Status(results.iloc[0, 0])

    def update_job_status(self, job_id: int, status: Status):
        """
        Update status of specified job
        """
        query = """
            UPDATE validation_job

            SET job_status = %s

            WHERE validation_job_id = %s
        """
        values = (status.value, job_id)

        self.execute_command(query, values)

    def insert_job_activity(self, job_id: int, activity_type: ActivityType, comment: str = None):
        """
        Insert an activity with optional comment for the specified job ID
        """
        query = """
            INSERT INTO activity (validation_job_id, activity_type, comment)
                VALUES (%s, %s, %s)
        """
        values = (job_id, activity_type.value, comment)

        self.execute_command(query, values)

    def check_for_any_failed_step(self, job_id: int) -> bool:
        """
        Return true if at least one step failed for the specified job ID
        """
        query = """
            SELECT EXISTS (
                SELECT
                    1
                
                FROM validation_step
                
                WHERE validation_job_id = %s
                  AND status = %s
            )
        """
        values = (job_id, Status.Failed.value)

        results = self.execute_select(query, values)

        return results.iloc[0, 0]

    def update_step_status(self, step_id: int, status: Status, started_at: datetime.datetime = None,
                           ended_at: datetime.datetime = None):
        """
        Update status of the specified step ID, optional update of the start and/or end times
        """
        time_update = ''
        if started_at is not None:
            time_update += ', started_at = %s'
        if ended_at is not None:
            time_update += ', ended_at = %s'

        query = f"""
            UPDATE validation_step

            SET status = %s
                {time_update}

            WHERE validation_step_id = %s
        """
        if started_at is not None and ended_at is not None:
            values = (status.value, started_at, ended_at, step_id)
        elif started_at is not None:
            values = (status.value, started_at, step_id)
        elif ended_at is not None:
            values = (status.value, ended_at, step_id)
        else:
            values = (status.value, step_id)

        self.execute_command(query, values)

    def insert_step_activity(self, step_id: int, activity_type: ActivityType, comment: str = None):
        """
        Insert activity with optional comment for specified step
        """
        query = """
            INSERT INTO activity (validation_step_id, activity_type, comment)
                VALUES (%s, %s, %s)
        """
        values = (step_id, activity_type.value, comment)

        self.execute_command(query, values)

    def get_step_fail_job_on_error(self, step_id: int) -> bool:
        """
        Return true if specified step failure should make the whole job fail
        """
        query = """
            SELECT
                fail_job_on_error
            
            FROM validation_step
            
            WHERE validation_step_id = %s
        """
        values = (step_id,)

        results = self.execute_select(query, values)

        return results.iloc[0, 0]

    def insert_job_file(self, job_id: int, file_type: FileType, filepath: CloudPath, display_name: str):
        """
        Insert job file record to vse_file and validation_job_file tables
        """
        query = """
            WITH new_vse_file_id AS (
                INSERT INTO vse_file (display_name, internal_filename, file_type)
                    VALUES (%s, %s, %s)
                    RETURNING vse_file_id
            )

            INSERT INTO validation_job_file (validation_job_id, vse_file_id)
                VALUES (%s, (SELECT vse_file_id FROM new_vse_file_id))
        """
        values = (display_name, filepath.name, file_type.value, job_id)
        self.execute_command(query, values)

    def insert_step_file(self, step_id: int, file_type: FileType, filepath: CloudPath, display_name: str):
        """
        Insert job file record to vse_file and validation_step_file tables
        """
        query = """
            WITH new_vse_file_id AS (
                INSERT INTO vse_file (display_name, internal_filename, file_type)
                    VALUES (%s, %s, %s)
                    RETURNING vse_file_id
            )

            INSERT INTO validation_step_file (validation_step_id, vse_file_id)
                VALUES (%s, (SELECT vse_file_id FROM new_vse_file_id))
        """
        values = (display_name, filepath.name, file_type.value, step_id)
        self.execute_command(query, values)

    def get_job_product_layer_boundary_file(self, job_id: int) -> CloudPath:
        """
        Get the product layer boundary filename for the specified job ID
        """
        query = """
            SELECT 
                f.internal_filename
            
            FROM validation_job AS j
            
            LEFT JOIN product_layer AS p
                USING (product_layer_id)
                
            LEFT JOIN boundary AS b
                USING (boundary_id)
                
            LEFT JOIN vse_file AS f
                USING (vse_file_id)
            
            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        if len(results.index) == 0:
            raise ClmsVseException(f"No product layer boundary file has been found for job ID: {job_id}")
        elif len(results.index) > 1:
            raise ClmsVseException(f"Multiple boundary files have been found for job ID: {job_id}")
        else:
            boundary_filename = results.iloc[0, 0]

        return utils.get_internal_data_s3_path(boundary_filename)

    def get_job_product_layer_type(self, job_id: int) -> ProductLayerType:
        """
        Get the product layer type for the specified job ID
        """
        query = """
            SELECT
                p.product_layer_type
            
            FROM validation_job AS j
                        
            LEFT JOIN product_layer AS p
                USING (product_layer_id)
            
            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return ProductLayerType(results.iloc[0, 0])

    def get_job_product_layer_name(self, job_id: int) -> str:
        """
        Get the product layer name for the specified job ID
        """
        query = """
            SELECT
                p.product_layer_name

            FROM validation_job AS j

            LEFT JOIN product_layer AS p
                USING (product_layer_id)

            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return results.iloc[0, 0]

    def get_job_product_estimator_method(self, job_id: int) -> EstimatorMethod:
        """
        Get the product estimated method for the specified job ID
        """
        query = """
            SELECT
                p.estimator_method

            FROM validation_job AS j

            LEFT JOIN product_layer AS p
                USING (product_layer_id)

            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return EstimatorMethod(results.iloc[0, 0])

    def get_report_style_template(self, logger):
        """
        Get the uploaded report style template from the database
        """
        query = """
            SELECT
                internal_filename

            FROM vse_file

            WHERE
                vse_file_id = (

                    SELECT
                        vse_file_id

                    FROM report_style

                    LIMIT 1
            );
            """

        results = self.execute_select(query)

        report_template_file = None
        if len(results.index) > 0:
            report_template_file = results.iloc[0, 0]

        if not report_template_file:
            logger.warning(f"No report template file has been found")
            return None

        return utils.get_internal_data_s3_path(report_template_file)

    def get_job_bin_boundaries(self, job_id: int) -> list[int]:
        """
        Get a list of bin boundaries for the specified job ID
        """
        query = """
            SELECT
                j.bin_boundaries

            FROM validation_job AS j

            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return results.iloc[0, 0]

    def get_job_is_first_bin_separate(self, job_id: int) -> bool:
        """
        Get the IsFirstBinSeparate boolean for the specified job ID
        """
        query = """
            SELECT
                j.is_first_bin_separate
                
            FROM validation_job AS j
            
            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return bool(results.iloc[0, 0])

    def get_job_validation_files(self, job_id: int) -> dict[FileType, CloudPath]:
        """
        Get the job validation filepaths for both blind and plausibility validations for the specified job ID
        """
        query = """
            WITH validation_file_ids AS (
                -- Select both validation files
                SELECT 
                    v.blind_validation_file_id, 
                    v.plausibility_validation_file_id
                
                FROM validation_job AS j
                
                LEFT JOIN validation_dataset_version AS v
                    USING (validation_dataset_version_id)
                
                WHERE j.validation_job_id = %s
            ),
            
            unioned_validation_file_ids AS (
                -- Union validation files
                SELECT blind_validation_file_id FROM validation_file_ids
                
                UNION
                
                SELECT plausibility_validation_file_id FROM validation_file_ids
            )
            
            SELECT 
                f.file_type,
                f.internal_filename
                
            FROM vse_file AS f
            
            WHERE f.vse_file_id IN (SELECT * FROM unioned_validation_file_ids)
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        if len(results.index) == 0:
            raise ClmsVseException(f"No validation files found for job ID: {job_id}")
        elif len(results.index) > 2:
            raise ClmsVseException(f"More than two validation files found for job ID: {job_id}")

        # Convert file type to enum
        results['file_type'] = results['file_type'].apply(lambda x: FileType(x))

        # Get internal file path from filename
        results['internal_filepath'] = results['internal_filename'].apply(utils.get_internal_data_s3_path)

        # Convert to dictionary
        validation_filepaths = dict(zip(results['file_type'], results['internal_filepath']))

        return validation_filepaths

    def get_job_product_layer_dataset_access_details(self, job_id: int) -> pd.Series:
        """
        Get the access details to the product layer dataset
        """
        query = """
            SELECT 
                p.is_using_internal_vse_service,
                p.is_product_layer_data_compressed,
                p.product_layer_dataset_path,
                p.product_layer_version_and_revision,
                p.years,
                p.external_file_endpoint,
                p.external_bucket_name,
                p.external_access_key_id,
                p.external_secret
            
            FROM validation_job AS j

            LEFT JOIN product_layer AS p
                USING (product_layer_id)

            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return results.iloc[0]

    def get_job_qc_tool_output(self, job_id: int) -> CloudPath | None:
        """
        Get the QC tool JSON output for the specified job
        """
        query = """
            SELECT
                f.internal_filename
                
            FROM validation_job AS j
            
            JOIN validation_job_file AS jf
                USING (validation_job_id)
            
            JOIN vse_file AS f
               ON jf.vse_file_id = f.vse_file_id
              AND f.file_type = %s
            
            WHERE j.validation_job_id = %s
        """
        values = (FileType.QCToolOutput.value, job_id)

        results = self.execute_select(query, values)

        if len(results.index) == 0:
            # No error as QC tool output is optional
            return None
        elif len(results.index) > 1:
            raise ClmsVseException(f"Multiple QC tool outputs found for job ID: {job_id}")
        else:
            return utils.get_internal_data_s3_path(results.iloc[0, 0])

    def get_job_extracted_validation_files(self, job_id: int) -> dict[FileType, CloudPath]:
        """
        Get the validation filepaths with map value extrated for the specified job ID
        """
        query = """
            SELECT
                f.file_type,
                f.internal_filename
            
            FROM validation_job AS j
            
            INNER JOIN validation_job_file AS jf
                USING (validation_job_id)
        
            INNER JOIN vse_file AS f
               ON jf.vse_file_id = f.vse_file_id
              AND f.file_type IN %s
            
            WHERE j.validation_job_id = %s
        """
        values = ((FileType.ExtractedBlindValidation.value, FileType.ExtractedPlausibilityValidation.value), job_id)

        results = self.execute_select(query, values)

        if len(results.index) == 0:
            raise RuntimeError(f"No extracted validation files found for job ID: {job_id}")
        elif len(results.index) > 2:
            raise RuntimeError(f"More than two extracted validation files found for job ID: {job_id}")

        # Convert file type to enum
        results['file_type'] = results['file_type'].map(FileType)

        # Get internal file path from filename
        results['internal_filepath'] = results['internal_filename'].apply(utils.get_internal_data_s3_path)

        # Convert to dictionary
        validation_filepaths = dict(zip(results['file_type'], results['internal_filepath']))

        return validation_filepaths

    def get_job_validation_value_column(self, job_id):
        """
        Get the validation dataset value column for the specified job ID
        """
        query = """
            SELECT 
                v.value_column
            
            FROM validation_job AS j
            
            LEFT JOIN validation_dataset_version AS v
                USING (validation_dataset_version_id)
            
            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return results.iloc[0, 0]

    def get_job_validation_map_field_name(self, job_id):
        """
        Get the validation dataset map field name for the specified job ID.
        """
        query = """
            SELECT
                v.map_column

            FROM validation_job AS j

            LEFT JOIN validation_dataset_version AS v
                USING (validation_dataset_version_id)

            WHERE j.validation_job_id = %s
        """
        values = (job_id,)

        results = self.execute_select(query, values)

        return results.iloc[0, 0]

    def get_job_aggregated_categories(self, job_id: int) -> list[dict]:
        """
        Get aggregated categories for the specified job.

        Returns an empty list if none are defined.
        """
        sql = """
            SELECT aggregated_categories
            FROM validation_job
            WHERE validation_job_id = %s
        """

        df = self.execute_select(sql, (job_id,))

        if df.empty:
            raise RuntimeError(f"No validation_job found with id {job_id}")

        categories = df.iloc[0]['aggregated_categories']

        if categories is None:
            return []

        for index, category in enumerate(categories):
            if 'DisplayName' not in category or 'Values' not in category:
                raise ValueError(f"Aggregated category at index {index} must contain DisplayName and Values")

            if not isinstance(category['Values'], list):
                raise ValueError(f"Values for aggregated category '{category.get('DisplayName')}' must be a list")

        return categories
