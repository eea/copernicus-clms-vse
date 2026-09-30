"""
Processes GRAMD product layer datasets and produces output datasets.

The scenario defines how the results are aggregated, e.g. EEA38 returns results for whole dataset,
BGR for each Biogeographical region, VA for each Validation Area.

GRAMD confusion matrix types differentiate between confusion matrix and agreement table types.
"""
from collections import Counter
import os
import tempfile

import geopandas
from logzero import logger
import pandas as pd

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType, VALIDATION_TYPE_MAPPING
from clms_vse.validation import utils, docx_generation
from clms_vse.validation.clms_vse_exception import ClmsVseException
from clms_vse.validation.confusion_matrix_type import ConfusionMatrixType
from clms_vse.validation.output_files import create_output_files
from clms_vse.validation.product_layer import ProductLayer, PRODUCT_LAYER_EXCLUDED_VALUES
from clms_vse.validation.validation_scenario import ValidationScenario, SCENARIO_PARAMETERS_MAPPING

TOTAL_COLUMN = 'Total'


def main(job_id: int, step_id: int, scenario: str, confusion_matrix_type: str) -> tuple[bool, None | str]:
    """
    Create confusion matrix or agreement table for GRAMD product layer
    """
    logger.info("--- Create GRAMD table: %s, scenario %s ---", confusion_matrix_type, scenario)

    # Convert scenario to enum
    scenario = ValidationScenario(scenario)
    scenario_parameters = SCENARIO_PARAMETERS_MAPPING[scenario]

    # Convert confusion matrix type to enum
    analysis_type = ConfusionMatrixType(confusion_matrix_type)

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    # Get validation files
    validation_filepaths = clms_vse_repo.get_job_validation_files(job_id)

    # Get the product layer name and type
    logger.info("Retrieving the product layer name from database")
    product_layer_name = clms_vse_repo.get_job_product_layer_name(job_id)

    # Get the first product year from product layer access settings
    logger.info("Retrieving the product layer access details from database")
    product_layer_access_details = clms_vse_repo.get_job_product_layer_dataset_access_details(job_id)
    product_year = int(product_layer_access_details['years'].split('-')[0])

    # Get the report style template file
    logger.info("Retrieving the report style template")
    report_style_template = clms_vse_repo.get_report_style_template(logger)

    # Get excluded values for product layer if defined
    logger.info("Getting excluded values for product layer")
    product_layer = ProductLayer(product_layer_name)
    if product_layer not in PRODUCT_LAYER_EXCLUDED_VALUES:
        raise ClmsVseException(f"Excluded values not defined for product layer: {product_layer.value}")
    excluded_values = PRODUCT_LAYER_EXCLUDED_VALUES[product_layer]

    # Set map and value columns based on the product year
    map_column = f'GRAME{product_year}_Map'
    val_column_conf_matrix = f'GRAMD{str(product_year)[-2:]}_Val_Count'

    # Set mowing instance value columns based on the product year
    num_mowing_instances = 4
    mowing_instance_columns = [f'GRAMD{str(product_year)[-2:]}_{i}_Val' for i in range(1, num_mowing_instances + 1)]

    # Check files exist
    logger.info("Checking input files are valid")
    expected_columns = [map_column, val_column_conf_matrix] + mowing_instance_columns
    if scenario_parameters.group_column is not None:
        expected_columns.append(scenario_parameters.group_column)
    utils.check_validation_files_are_valid(validation_filepaths.values(), expected_columns)

    files_created_num = Counter()
    report_tables = {}

    try:
        for file_type, validation_filepath in validation_filepaths.items():
            # Read file
            validation_gdf = geopandas.read_file(validation_filepath)

            # Remove any rows with excluded values either in Map or Val columns, they should not appear in analysis
            validation_gdf = validation_gdf.loc[(
                ~validation_gdf[[val_column_conf_matrix, map_column]].isin(excluded_values)
            ).all(axis=1)]

            # Remove rows with NaNs
            validation_gdf = validation_gdf.loc[
                (~validation_gdf[[val_column_conf_matrix, map_column]].isna()).all(axis=1)
            ]
            validation_type = VALIDATION_TYPE_MAPPING[file_type]

            if analysis_type == ConfusionMatrixType.GRAMDCount:
                val_column = val_column_conf_matrix
            elif analysis_type == ConfusionMatrixType.GRAMDAgreement:
                # NOTE: The val columns are defined within the agreement function
                val_column = None
            else:
                raise ValueError(f"Unexpected GRAMD analysis type: {confusion_matrix_type}")

            if scenario_parameters.group_column is not None:
                report_tables[validation_type] = {}
                for group_name, group_validation_gdf in validation_gdf.groupby(scenario_parameters.group_column):
                    logger.info("Processing scenario: %s", group_name)
                    result_df = process_gramd(clms_vse_repo, job_id, step_id, validation_type, scenario, analysis_type,
                                              map_column, val_column, num_mowing_instances, mowing_instance_columns,
                                              group_validation_gdf, group_name, product_layer_name, files_created_num)
                    report_tables[validation_type][group_name] = result_df

            else:
                result_df = process_gramd(clms_vse_repo, job_id, step_id, validation_type, scenario, analysis_type,
                                          map_column, val_column, num_mowing_instances, mowing_instance_columns,
                                          validation_gdf, scenario.name, product_layer_name, files_created_num)
                report_tables[validation_type] = result_df

        # Create report document
        with tempfile.TemporaryDirectory() as tmp_dir:
            documents_to_merge = []

            if scenario == ValidationScenario.EEA38:
                validation_type = scenario.value
                document = docx_generation.create_figure_document(report_tables, scenario, validation_type,
                                                                  analysis_type, report_style_template, tmp_dir)
                documents_to_merge.append(document)

            else:
                for key, tables in report_tables.items():
                    validation_type = key
                    document = docx_generation.create_figure_document(tables, scenario, validation_type,
                                                                      analysis_type, report_style_template, tmp_dir)
                    documents_to_merge.append(document)

            # If figure document available, merge together into master document
            if documents_to_merge:
                docx_merged = docx_generation.merge_documents(documents_to_merge)

                # Save to internal S3 filepath
                filepath = utils.create_internal_data_s3_filepath()
                docx_merged.save(filepath)

                # Save to temporary directory for uploading to VSE
                tmp_docx_file = os.path.join(tmp_dir, filepath.name)
                docx_merged.save(tmp_docx_file)

                # Upload to VSE
                filepath.upload_from(tmp_docx_file)
                docx_display_name = f'{FileType.OutputDocx.name}_{job_id}_{scenario.name}_Tables_{analysis_type.name}.docx'
                clms_vse_repo.insert_step_file(step_id, FileType.OutputDocx, filepath, docx_display_name)
                files_created_num['docx'] += 1


    except:
        # Try-except only to ensure activity for created files is recorded in finally even if step not fully completed
        raise

    finally:
        if files_created_num.total() > 0:
            # Add single activity to record total number of created files
            clms_vse_repo.insert_step_activity(step_id, ActivityType.ObjectCreated,
                                               f'{files_created_num.total()} files created: {files_created_num['csv']} '
                                               f'CSV, {files_created_num['png']} PNG, {files_created_num['docx']} DOCX')
    logger.info("--- End ---")

    return True, None


def process_gramd(clms_vse_repo: ClmsVseRepo, job_id: int, step_id: int, validation_type: str,
                  scenario: ValidationScenario, confusion_matrix_type: ConfusionMatrixType,
                  map_column: str, val_column: str | None, num_mowing_instances: int,
                  mowing_instance_columns: list[str], validation_gdf: geopandas.GeoDataFrame, group_name: str | None,
                  product_layer_name: str, files_created_num: Counter) -> pd.DataFrame:
    """
    Process GRAMD data to generate confusion matrix tables and output files
    """
    # Define base display name for output files
    display_name_base = f'{job_id}_{validation_type}_{scenario.name}_{group_name}_{confusion_matrix_type.name}'

    # Create GRAMD confusion matrix dataframe
    if confusion_matrix_type == ConfusionMatrixType.GRAMDCount:
        gramd_confusion_matrix_df = create_gramd_confusion_matrix(validation_gdf, map_column, val_column,
                                                                  num_mowing_instances)
        create_output_files(gramd_confusion_matrix_df.copy(), confusion_matrix_type, display_name_base, validation_type,
                            product_layer_name, group_name, clms_vse_repo, files_created_num, step_id)
        return gramd_confusion_matrix_df

    # Create GRAMD agreement dataframe
    elif confusion_matrix_type == ConfusionMatrixType.GRAMDAgreement:
        gramd_agreement_df = create_gramd_agreement_table(validation_gdf, map_column, num_mowing_instances,
                                                          mowing_instance_columns)
        create_output_files(gramd_agreement_df.copy(), confusion_matrix_type, display_name_base, validation_type,
                            product_layer_name, group_name, clms_vse_repo, files_created_num, step_id)
        return gramd_agreement_df

    else:
        raise ValueError(f"Unexpected GRAMD analysis type: {confusion_matrix_type}")


def create_gramd_confusion_matrix(validation_gdf: pd.DataFrame, map_column: str,
                                  val_column: str, num_mowing_instances: int, mowing_events_column: str="Mowing events",
                                  no_grassland_val=253) -> pd.DataFrame:
    """
    Create GRAMD confusion matrix
    """
    # Construct row/column values
    mowing_instances_range = list(range(1, num_mowing_instances + 1))
    row_values = [0] + mowing_instances_range
    col_values = row_values + [no_grassland_val]

    # Create pivot table for confusion matrix between map + val column
    gramd_confusion_matrix_df = (
        validation_gdf[[map_column, val_column]]
        .pivot_table(index=map_column, columns=val_column, aggfunc="size", fill_value=0)
        .reindex(index=row_values, columns=col_values, fill_value=0)
    )
    gramd_confusion_matrix_df.columns.name = None
    gramd_confusion_matrix_df = gramd_confusion_matrix_df.reset_index()

    # Format column names + types
    no_grassland_col = f'{no_grassland_val}: no grassland'
    gramd_confusion_matrix_df = gramd_confusion_matrix_df.rename(
        columns={map_column: mowing_events_column, no_grassland_val: no_grassland_col}
    )
    all_columns = [0] + mowing_instances_range + [no_grassland_col]
    gramd_confusion_matrix_df[all_columns] = gramd_confusion_matrix_df[all_columns].astype("Int64")

    # Calculate total column and row
    gramd_confusion_matrix_df[TOTAL_COLUMN] = gramd_confusion_matrix_df[all_columns].sum(axis=1)
    gramd_confusion_matrix_df.loc[TOTAL_COLUMN] = gramd_confusion_matrix_df.sum(axis=0)

    # Re-index dataframe
    gramd_confusion_matrix_df.drop(columns=[mowing_events_column], inplace=True)
    gramd_confusion_matrix_df.index.name = mowing_events_column
    return gramd_confusion_matrix_df


def create_gramd_agreement_table(validation_gdf: pd.DataFrame, map_column: str, num_mowing_instances: int,
                                 mowing_instance_columns: list[str], mowing_events_col: str="Mowing events",
                                 total_mowing_dates_col: str="Total mowing dates",
                                 mowing_dates_confirmed_col: str="Mowing dates confirmed",
                                 agreement_col: str="Agreement [%]") -> pd.DataFrame:
    """
    Create GRAMD agreement table
    """
    agreement_df = validation_gdf[validation_gdf[map_column].between(1, num_mowing_instances)]
    agreement_df = agreement_df.rename(columns={map_column: mowing_events_col})

    # Convert no grassland values to 0, count as not confirmed date
    no_grassland_mask = ~(agreement_df[mowing_instance_columns].isin([0, 1]))
    agreement_df[mowing_instance_columns] = agreement_df[mowing_instance_columns].mask(no_grassland_mask, 0)

    agreement_df[total_mowing_dates_col] = agreement_df[mowing_events_col]
    agreement_df[mowing_dates_confirmed_col] = agreement_df.apply(
        lambda row: row[[col for col in mowing_instance_columns]].sum(), axis=1,
    )
    agreement_df = agreement_df[[mowing_events_col, total_mowing_dates_col, mowing_dates_confirmed_col]]

    # Sum mowing dates
    agreement_df = agreement_df.groupby(mowing_events_col).agg(
        **{
            total_mowing_dates_col: (total_mowing_dates_col, 'sum'),
            mowing_dates_confirmed_col: (mowing_dates_confirmed_col, 'sum'),
        }
    )

    # Add total row
    new_rows = range(1, num_mowing_instances + 1)
    agreement_df = agreement_df.reindex(new_rows, fill_value=0)
    agreement_df.loc[TOTAL_COLUMN] = agreement_df.sum(axis=0)

    # Calculate agreement % column
    agreement_df[agreement_col] = (
            agreement_df[mowing_dates_confirmed_col] / agreement_df[total_mowing_dates_col]
    ).fillna(0)

    return agreement_df
