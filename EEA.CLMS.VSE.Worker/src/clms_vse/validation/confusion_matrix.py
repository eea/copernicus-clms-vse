"""
Create confusion matrices for validation data

The scenario defines how the results are aggregated, e.g. EEA38 returns results for whole dataset,
BGR for each Biogeographical region, VA for each Validation Area.

The confusion matrix type defines the output type, e.g. either confusion matrix for counts,
weighted confusion matrix or accuracy table.

The calculation are based on the following articles:
    Stephen V. Stehman (2014) Estimating area and map accuracy for stratified
        random sampling when the strata are different from the map classes, International Journal of
        Remote Sensing, 35:13, 4923-4939, DOI: 10.1080/01431161.2014.930207,
    Olofsson et al. (2014) Good practices for estimating area and assessing accuracy of land change, Remote Sensing
        of Environment, 148, 42-57, DOI: 10.1016/j.rse.2024.02.015

Equation numbers cited in function docstring refer to the above.
"""
from collections import Counter
from decimal import Decimal
from enum import Enum
import os
import re
import tempfile
from typing import Union

import numpy as np
import geopandas
from logzero import logger
import matplotlib.pyplot as plt
import pandas as pd
from plottable import ColumnDefinition, Table

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.validation.confusion_matrix_type import ConfusionMatrixType
from clms_vse.repo.estimator_method import EstimatorMethod
from clms_vse.repo.file_type import FileType, VALIDATION_TYPE_MAPPING
from clms_vse.repo.product_layer_type import ProductLayerType
from clms_vse.validation import utils, docx_generation
from clms_vse.validation.clms_vse_exception import ClmsVseException
from clms_vse.validation.product_layer import ProductLayer, PRODUCT_LAYER_EXCLUDED_VALUES
from clms_vse.validation.validation_scenario import ValidationScenario, SCENARIO_PARAMETERS_MAPPING

TOTAL_COLUMN = 'Total'
SAMPLE_STRATA = 'Strata'  # Lowest level of strata should be used for analysis
STRATA_SAMPLE_SIZE = 'strata_sample_size'
STRATA_POPULATION_SIZE = 'strata_population_size'
Z_SCORE = 1.96  # z-score for a 95% confidence interval, margin of error is standard error * z score


def main(job_id: int, step_id: int, scenario: str, confusion_matrix_type: str) -> tuple[bool, None | str]:
    """
    Create count, weighted confusion matrix or accuracies
    """
    logger.info("--- Create confusion matrix: %s, scenario %s ---", confusion_matrix_type, scenario)

    # Convert scenario to enum
    scenario = ValidationScenario(scenario)
    scenario_parameters = SCENARIO_PARAMETERS_MAPPING[scenario]

    # Convert confusion matrix type to enum
    confusion_matrix_type = ConfusionMatrixType(confusion_matrix_type)

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    # Get validation files
    logger.info("Retrieving validation filepaths with extracted values from database")
    validation_filepaths = clms_vse_repo.get_job_extracted_validation_files(job_id)

    # Get the validation dataset value column
    logger.info("Retrieving the value column name from database")
    val_column = clms_vse_repo.get_job_validation_value_column(job_id)

    # Get the product layer name and type
    logger.info("Retrieving the product layer name and type from database")
    product_layer_name = clms_vse_repo.get_job_product_layer_name(job_id)
    product_layer_type = clms_vse_repo.get_job_product_layer_type(job_id)

    # Get the product estimator type
    logger.info("Retrieving the product statistical estimator method from database")
    estimator_method = clms_vse_repo.get_job_product_estimator_method(job_id)

    # Get the report style template file
    logger.info("Retrieving the report style template")
    report_style_template = clms_vse_repo.get_report_style_template(logger)

    # Get the aggregated categories if applicable
    job_aggregated_categories = None
    if product_layer_type in (ProductLayerType.CategoricalRaster, ProductLayerType.CategoricalVector):
        job_aggregated_categories = clms_vse_repo.get_job_aggregated_categories(job_id)

    # Get excluded values for product layer if defined
    logger.info("Getting excluded values for product layer")
    product_layer = ProductLayer(product_layer_name)
    if product_layer not in PRODUCT_LAYER_EXCLUDED_VALUES:
        raise ClmsVseException(f"Excluded values not defined for product layer: {product_layer.value}")
    excluded_values = PRODUCT_LAYER_EXCLUDED_VALUES[product_layer]

    # Check files exist
    logger.info("Checking input files are valid")
    expected_columns = [utils.MAP_COLUMN, val_column, scenario_parameters.weight_column, SAMPLE_STRATA]
    if scenario_parameters.group_column is not None:
        expected_columns.append(scenario_parameters.group_column)
    utils.check_validation_files_are_valid(validation_filepaths.values(), expected_columns)

    files_created_num = Counter()
    report_tables = {}
    overall_tables = {}

    try:
        for file_type, validation_filepath in validation_filepaths.items():
            # Read file
            validation_gdf = geopandas.read_file(validation_filepath)

            # Remove any rows with excluded values either in Map or Val columns, they should not appear in analysis
            validation_gdf = validation_gdf.loc[(~validation_gdf[[val_column, utils.MAP_COLUMN]].isin(excluded_values)).all(axis=1)]

            # Remove rows with NaNs
            validation_gdf = validation_gdf.loc[
                (~validation_gdf[[val_column, utils.MAP_COLUMN]].isna()).all(axis=1)
            ]

            # Convert the weight column to float
            weight_column = scenario_parameters.weight_column

            validation_gdf = convert_weight_column(
                validation_gdf,
                weight_column
            )

            # If categorical data, compile a list of all unique categorical classes in the value and map columns
            all_row_classes = []
            if product_layer_type in (ProductLayerType.CategoricalRaster, ProductLayerType.CategoricalVector):
                # Categorical data can be cast to int
                validation_gdf[[val_column, utils.MAP_COLUMN]] = (
                    validation_gdf[[val_column, utils.MAP_COLUMN]].astype(int)
                )

                if job_aggregated_categories:
                    validation_gdf = apply_aggregated_categories(
                        validation_gdf,
                        job_aggregated_categories=job_aggregated_categories,
                        columns=[val_column, utils.MAP_COLUMN]
                    )

                all_row_classes = pd.unique(pd.concat([
                    validation_gdf[val_column],
                    validation_gdf[utils.MAP_COLUMN],
                ]).values).tolist()

            # If continuous data, categorise into bins
            elif product_layer_type == ProductLayerType.ContinuousRaster:

                bin_boundaries = clms_vse_repo.get_job_bin_boundaries(job_id)
                is_first_bin_separate = clms_vse_repo.get_job_is_first_bin_separate(job_id)

                # NOTE: leaving `all_rows_classes` empty for continuous datasets as they are all added by construction
                validation_gdf = categorise_columns_into_bins(validation_gdf, columns=[utils.MAP_COLUMN, val_column],
                                                              bin_boundaries=bin_boundaries,
                                                              is_first_bin_separate=is_first_bin_separate)

            # Create confusion matrix per group
            validation_type = VALIDATION_TYPE_MAPPING[file_type]

            if scenario_parameters.group_column is not None:
                report_tables[validation_type] = {}
                for group_name, group_validation_gdf in validation_gdf.groupby(scenario_parameters.group_column):
                    logger.info("Processing scenario: %s", group_name)
                    result_df = process_validation_data(clms_vse_repo, job_id, step_id, validation_type, scenario,
                                                        confusion_matrix_type, val_column,
                                                        scenario_parameters.weight_column, group_validation_gdf,
                                                        group_name, product_layer_name, files_created_num,
                                                        all_row_classes, estimator_method)
                    report_tables[validation_type][group_name] = result_df

            else:
                result_df = process_validation_data(clms_vse_repo, job_id, step_id, validation_type, scenario,
                                                    confusion_matrix_type, val_column, scenario_parameters.weight_column,
                                                    validation_gdf, scenario.name, product_layer_name, files_created_num,
                                                    all_row_classes, estimator_method)
                report_tables[validation_type] = result_df

            # Create a table of overall values for just the accuracy confusion matrix
            if confusion_matrix_type == ConfusionMatrixType.Accuracy:
                logger.info("Creating overall tables")
                overall_tables[validation_type] = create_overall_accuracy_table(clms_vse_repo, job_id, step_id,
                                                                                validation_type, scenario,
                                                                                confusion_matrix_type, val_column,
                                                                                scenario_parameters.weight_column,
                                                                                scenario_parameters.group_column,
                                                                                validation_gdf, product_layer_name,
                                                                                files_created_num, estimator_method,
                                                                                all_row_classes)

        # Create report document
        with tempfile.TemporaryDirectory() as tmp_dir:
            documents_to_merge = []

            if scenario == ValidationScenario.EEA38:
                validation_type = scenario.value
                document = docx_generation.create_figure_document(report_tables, scenario, validation_type, confusion_matrix_type, report_style_template, tmp_dir)
                documents_to_merge.append(document)

            else:
                for key, tables in report_tables.items():
                    validation_type = key
                    document = docx_generation.create_figure_document(tables, scenario, validation_type, confusion_matrix_type, report_style_template, tmp_dir)
                    documents_to_merge.append(document)

            # Create overall report table
            if confusion_matrix_type == ConfusionMatrixType.Accuracy:
                validation_type = 'Overall'
                document = docx_generation.create_figure_document(overall_tables, scenario, validation_type, confusion_matrix_type, report_style_template, tmp_dir)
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
                docx_display_name = f'{FileType.OutputDocx.name}_{job_id}_{scenario.name}_Tables_{confusion_matrix_type.name}.docx'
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


def apply_aggregated_categories(validation_gdf: geopandas.GeoDataFrame, job_aggregated_categories: list[dict],
                                columns: list[str]) -> geopandas.GeoDataFrame():
    """
    Combine multiple raw category values into aggregated classes.

    Expected job_aggregated_categories format:
    [
        {
            "DisplayName": "Category name",
            "Values": [1, 2, 3]
        },
        ...
    ]

    If a value is not present in job_aggregated_categories, it is kept unchanged.
    """

    value_to_aggregated = {}

    for index, category in enumerate(job_aggregated_categories):
        display_name = str(category['DisplayName'])
        values = category['Values']

        for raw_value in values:
            raw_value_str = str(raw_value)

            if raw_value_str in value_to_aggregated:
                raise ClmsVseException(
                    f"Value {raw_value} appears in more than one aggregated class"
                )

            # Map the raw value to its aggregated display name for later replacement
            value_to_aggregated[raw_value_str] = display_name

    # Apply value replacement
    # NOTE:
    # If an aggregated class DisplayName matches an existing raw class value (e.g. '1'),
    # then pd.crosstab() that is run later on will merge raw "1" values and aggregated values under the same
    # label in the confusion matrix. This is intentional and allows raw classes to be
    # merged into aggregated classes via naming.
    for column_name in columns:
        # Normalise to string so values like 1 and "1" do not diverge
        validation_gdf[column_name] = (
            validation_gdf[column_name]
            .astype(str)
            .map(lambda value: value_to_aggregated.get(value, value))
        )

    return validation_gdf


def categorise_columns_into_bins(validation_gdf: geopandas.GeoDataFrame, columns: list[str],
                                 bin_boundaries: list[Union[int, float, Decimal]], is_first_bin_separate: bool
                                 ) -> geopandas.GeoDataFrame:
    """
    Categorises continuous data into bins defined by the provided bin boundaries.
    If is_first_bin_separate is True, the first bin is an equality-only bin for the first boundary.
    Raises a ClmsVseException if any value is outside the bin ranges or fewer than two bins boundaries are provided.
    """
    if len(bin_boundaries) < 2:
        raise ClmsVseException("At least two bin boundaries are required.")

    bins = [float(b) for b in bin_boundaries]

    # pd.cut cannot handle Decimal values in bin boundaries so if the bin boundaries contain any non-integers convert all bins to float
    if not all(isinstance(b, int) for b in bins):
        bins = [float(b) for b in bins]
        logger.debug(f"Converted bins to float: {bins}")
    else:
        logger.debug(f"Bins kept as integers: {bins}")

    if is_first_bin_separate:
        # Make first bin equality-only by creating a tiny bin range
        epsilon = 1e-8
        bins_for_cut = [bins[0] - epsilon] + bins
        labels = [f'{bin_boundaries[0]}'] + [
            f'>{bin_boundaries[i]}-{bin_boundaries[i + 1]}' for i in range(len(bin_boundaries) - 1)
        ]
    else:
        bins_for_cut = bins
        labels = [f'>={bin_boundaries[0]}-{bin_boundaries[1]}'] + [
            f'>{bin_boundaries[i]}-{bin_boundaries[i + 1]}' for i in range(1, len(bin_boundaries) - 1)
        ]

    for col in columns:
        cut = pd.cut(
            validation_gdf[col],
            bins=bins_for_cut,
            labels=labels,
            include_lowest=True,
            right=True
        )

        # Raise exception if any value falls outside the bin range
        if cut.isna().any():
            out_of_range_vals = validation_gdf.loc[cut.isna(), col].unique()
            raise ClmsVseException(
                f"Column '{col}' contains values outside the bin range: {out_of_range_vals.tolist()}"
            )

        validation_gdf[col] = pd.Categorical(cut, categories=labels, ordered=True)

    return validation_gdf


def process_validation_data(clms_vse_repo: ClmsVseRepo, job_id: int, step_id: int, validation_type: str,
                            scenario: ValidationScenario, confusion_matrix_type: ConfusionMatrixType, val_column: str,
                            weight_column: str, validation_gdf: geopandas.GeoDataFrame, group_name: str | None,
                            product_layer_name: str, files_created_num: Counter, all_row_classes: list,
                            estimator_method: EstimatorMethod) -> pd.DataFrame:
    """
    Process validation data to generate confusion matrix tables and plots
    """
    # Define base display name for output files
    display_name_base = f'{job_id}_{validation_type}_{scenario.name}_{group_name}_{confusion_matrix_type.name}'

    # Create confusion matrices
    if confusion_matrix_type == ConfusionMatrixType.Accuracy:
        # Generate count confusion matrix
        confusion_matrix_count_df = create_count_confusion_matrix(validation_gdf, val_column)
        confusion_matrix_count_df = add_missing_classes(confusion_matrix_count_df, all_row_classes,
                                                        ConfusionMatrixType.Count)

        # Generate weighted confusion matrix
        confusion_matrix_weighted_df = create_weighted_confusion_matrix(validation_gdf, val_column, weight_column)
        confusion_matrix_weighted_df = add_missing_classes(confusion_matrix_weighted_df, all_row_classes,
                                                           ConfusionMatrixType.Weighted)

        # Generate accuracies, margin of errors and F-Score
        result_df = calculate_classes_accuracies(confusion_matrix_weighted_df, confusion_matrix_count_df, validation_gdf,
                                                 utils.MAP_COLUMN, val_column, weight_column, estimator_method)

        create_output_files(result_df, confusion_matrix_type, display_name_base, validation_type, product_layer_name,
                            group_name, clms_vse_repo, files_created_num, step_id)
        return result_df

    elif confusion_matrix_type == ConfusionMatrixType.Count:
        # Generate count confusion matrix
        confusion_matrix_count_df = create_count_confusion_matrix(validation_gdf, val_column)
        confusion_matrix_count_df = add_missing_classes(confusion_matrix_count_df, all_row_classes,
                                                        ConfusionMatrixType.Count)

        # We want to include both accuracies at the bottom of the count confusion matrix
        confusion_matrix_count_df.loc['producer_accuracy'] = confusion_matrix_count_df.loc[:, confusion_matrix_count_df.columns != TOTAL_COLUMN].apply(
            lambda col: calculate_accuracy(col))
        confusion_matrix_count_df.loc['user_accuracy'] = confusion_matrix_count_df.loc[confusion_matrix_count_df.index != TOTAL_COLUMN].apply(
            lambda row: calculate_accuracy(row), axis=1)

        create_output_files(confusion_matrix_count_df, confusion_matrix_type, display_name_base, validation_type,
                            product_layer_name, group_name, clms_vse_repo, files_created_num, step_id)
        return confusion_matrix_count_df

    elif confusion_matrix_type == ConfusionMatrixType.Weighted:
        # Generate weighted confusion matrix
        confusion_matrix_weighted_df = create_weighted_confusion_matrix(validation_gdf, val_column, weight_column)
        confusion_matrix_weighted_df = add_missing_classes(confusion_matrix_weighted_df, all_row_classes,
                                                           ConfusionMatrixType.Weighted)

        # We want to include both accuracies at the bottom of the weighted confusion matrix
        confusion_matrix_weighted_df.loc['producer_accuracy'] = confusion_matrix_weighted_df.loc[:, confusion_matrix_weighted_df.columns != TOTAL_COLUMN].apply(
            lambda col: calculate_accuracy(col))
        confusion_matrix_weighted_df.loc['user_accuracy'] = confusion_matrix_weighted_df.loc[confusion_matrix_weighted_df.index != TOTAL_COLUMN].apply(
            lambda row: calculate_accuracy(row), axis=1)

        create_output_files(confusion_matrix_weighted_df, confusion_matrix_type, display_name_base, validation_type,
                            product_layer_name, group_name, clms_vse_repo, files_created_num, step_id)
        return confusion_matrix_weighted_df

    else:
        raise ValueError(f"Unexpected confusion matrix type: {confusion_matrix_type}")


def create_count_confusion_matrix(validation_gdf: geopandas.GeoDataFrame, val_column: str) -> pd.DataFrame:
    """
    Create count confusion matrix
    """
    # Create confusion matrix for sample counts
    confusion_matrix_counts_df = pd.crosstab(validation_gdf[utils.MAP_COLUMN], validation_gdf[val_column], margins=True,
                                             margins_name=TOTAL_COLUMN, dropna=False)

    return confusion_matrix_counts_df


def create_weighted_confusion_matrix(validation_gdf: geopandas.GeoDataFrame, val_column: str, weight_column: str
                                     ) -> pd.DataFrame:
    """
    Create weighted confusion matrix
    Referring to Stehman's article, calculations are following equation (2) where y_u is defined by equation (14) for
    totals and (16) for other cells. However, calculations are kept weighted so the division by N (total number of
    samples) is omitted.
    """
    confusion_matrix_weighted_df = pd.crosstab(validation_gdf[utils.MAP_COLUMN], validation_gdf[val_column],
                                               values=validation_gdf[weight_column], margins=True,
                                               margins_name=TOTAL_COLUMN, dropna=False, aggfunc='sum')

    return confusion_matrix_weighted_df


def calculate_classes_accuracies(confusion_matrix_weighted_df: pd.DataFrame, confusion_matrix_count_df: pd.DataFrame,
                                 validation_gdf: geopandas.GeoDataFrame, map_column: str, val_column: str,
                                 weight_column: str, estimator_method: EstimatorMethod) -> pd.DataFrame:
    """
    Calculate user and producer accuracies, confidence intervals and F1 scores for classes
    """
    accuracy_df = pd.DataFrame()

    # Calculate user accuracy
    accuracy_df['user_accuracy'] = confusion_matrix_weighted_df.loc[confusion_matrix_weighted_df.index != TOTAL_COLUMN].apply(
        lambda row: calculate_accuracy(row), axis=1)
    has_user_accuracy = accuracy_df['user_accuracy'] > 0

    if estimator_method == EstimatorMethod.RatioEstimator:
        accuracy_df.loc[has_user_accuracy, 'user_accuracy_margin_of_error'] = accuracy_df.loc[has_user_accuracy].apply(
            lambda row: calculate_accuracy_standard_error_ratio_estimator(validation_gdf, row['user_accuracy'],
                                                                          confusion_matrix_weighted_df.at[row.name, TOTAL_COLUMN],
                                                                          row.name, map_column, map_column, val_column,
                                                                          weight_column), axis=1) * Z_SCORE

    elif estimator_method == EstimatorMethod.StratifiedEstimator:
        accuracy_df.loc[has_user_accuracy, 'user_accuracy_margin_of_error'] = accuracy_df.loc[has_user_accuracy].apply(
            lambda row: calculate_accuracy_standard_error_stratified_estimator(confusion_matrix_weighted_df,
                                                                               confusion_matrix_count_df, row.name,
                                                                               is_producer=False), axis=1) * Z_SCORE

    # Calculate producer accuracy
    accuracy_df['producer_accuracy'] = confusion_matrix_weighted_df.loc[:, confusion_matrix_weighted_df.columns != TOTAL_COLUMN].apply(
        lambda col: calculate_accuracy(col))
    has_producer_accuracy = accuracy_df['producer_accuracy'] > 0

    if estimator_method == EstimatorMethod.RatioEstimator:
        accuracy_df.loc[has_producer_accuracy, 'producer_accuracy_margin_of_error'] = accuracy_df.loc[has_producer_accuracy].apply(
            lambda row: calculate_accuracy_standard_error_ratio_estimator(validation_gdf, row['producer_accuracy'],
                                                                          confusion_matrix_weighted_df.at[TOTAL_COLUMN, row.name],
                                                                          row.name, val_column, map_column, val_column,
                                                                          weight_column), axis=1) * Z_SCORE

    elif estimator_method == EstimatorMethod.StratifiedEstimator:
        accuracy_df.loc[has_producer_accuracy, 'producer_accuracy_margin_of_error'] = accuracy_df.loc[has_producer_accuracy].apply(
            lambda row: calculate_accuracy_standard_error_stratified_estimator(confusion_matrix_weighted_df,
                                                                               confusion_matrix_count_df, row.name,
                                                                               is_producer=True), axis=1) * Z_SCORE

    accuracy_df['f1_score'] = 2 * accuracy_df['user_accuracy'] * accuracy_df['producer_accuracy'] / (
                accuracy_df['user_accuracy'] + accuracy_df['producer_accuracy'])

    return accuracy_df


def calculate_accuracy(values: pd.Series) -> float:
    """
    Calculate accuracy for given row or column following equation (27) in Stehman (2014)
    """
    class_value = values.name
    if class_value in values.index:
        total = values.at[TOTAL_COLUMN]
        if total > 0:
            return values.at[class_value] / values.at[TOTAL_COLUMN]
        else:
            return np.nan
    else:
        return 0


def calculate_accuracy_standard_error_ratio_estimator(validation_gdf: pd.DataFrame, accuracy: float,
                                                      class_total_weights: float, class_value: int,
                                                      accuracy_value_column: str, map_column: str, val_column: str,
                                                      weight_column: str) -> float:
    """
    Calculate standard error for given accuracy using the definition of the variance estimator for ratios, equation (28)
    in Stehman (2014). The finite population correction (fpc) term has been removed from the calculation as the sampling
    frame method used often gives low or zero fpc.
    """
    variance = 0
    for stratum, stratum_validation_gdf in validation_gdf.groupby(SAMPLE_STRATA):
        stratum_sample_size = len(stratum_validation_gdf)
        stratum_weight = stratum_validation_gdf.iloc[0][weight_column]
        stratum_population_size = stratum_sample_size * stratum_weight

        # Define indicators depending on accuracy
        y_indicator = ((stratum_validation_gdf[accuracy_value_column] == class_value) &
                       (stratum_validation_gdf[map_column] == stratum_validation_gdf[val_column]))
        x_indicator = (stratum_validation_gdf[accuracy_value_column] == class_value)

        # Calculate sample variances and covariance for the variance estimator
        y_sample_variance = calculate_stratum_indicator_sample_variance(y_indicator)
        x_sample_variance = calculate_stratum_indicator_sample_variance(x_indicator)
        sample_covariance = calculate_stratum_covariance(y_indicator, x_indicator)

        # Add stratum addend to variance estimator
        variance += stratum_population_size ** 2 * (
            y_sample_variance + accuracy ** 2 * x_sample_variance - 2 * accuracy * sample_covariance
        ) / stratum_sample_size

    variance = (1 / class_total_weights ** 2) * variance
    standard_error = variance ** 0.5

    return standard_error


def calculate_accuracy_standard_error_stratified_estimator(confusion_matrix_weighted_df: pd.DataFrame,
                                                           confusion_matrix_count_df: pd.DataFrame,
                                                           row_name: str | int, is_producer: bool) -> float:
    """
    Calculate standard error for user/producer accuracy using formulas (6) and (7) from Olofsson et al. (2014)
    """
    # Calculate user accuracy, variance and standard error
    num_samples = confusion_matrix_count_df.at[row_name, TOTAL_COLUMN]
    user_accuracy = calculate_accuracy(confusion_matrix_weighted_df.loc[row_name, :])
    if num_samples > 1:
        user_variance = user_accuracy * (1 - user_accuracy) / (num_samples - 1)
    else:
        user_variance = np.nan
    standard_error = user_variance ** 0.5

    # Continue to calculate producer accuracy if required, using user accuracy values
    if is_producer:
        # Retrieve the weighting of the row class from the validation table
        producer_accuracy = calculate_accuracy(confusion_matrix_weighted_df.loc[:, row_name])

        # Get the map population of strata (Nj. in Olofsson)
        # NOTE: equivalent to the total column in the weighted confusion matrix
        map_populations = confusion_matrix_weighted_df.loc[confusion_matrix_weighted_df.index != TOTAL_COLUMN, TOTAL_COLUMN].to_dict()

        # Estimate the reference population of strata (^N.j in Olofsson) and calculate right sum
        reference_population = 0
        addend = 0
        for strata, map_population in map_populations.items():
            n_ij = confusion_matrix_count_df.at[strata, row_name]
            n_idot = confusion_matrix_count_df.at[strata, TOTAL_COLUMN]

            # Ignore class with 1 or less sample
            if n_idot <= 1:
                continue

            reference_population += map_population * n_ij / n_idot
            if strata != row_name:
                addend += map_population**2 * n_ij / n_idot * (1 - n_ij/n_idot) / (n_idot-1)

        # Calculate producer's accuracy variance
        if reference_population > 0:
            producer_variance = 1 / reference_population**2 * (map_populations[row_name]**2 * (1-producer_accuracy)**2 * user_variance +
                                                               producer_accuracy**2 * addend)
        else:
            producer_variance = np.nan

        standard_error = producer_variance ** 0.5

    return standard_error


def calculate_stratum_indicator_sample_variance(indicator: pd.Series) -> float:
    """
    Calculate the stratum indicator sample variance as defined by equation (26) in Stehman (2014)
    """
    return ((indicator - indicator.mean()) ** 2 / (len(indicator) - 1)).sum()


def calculate_stratum_covariance(y_indicator: pd.Series, x_indicator: pd.Series) -> float:
    """
    Calculate the stratum sample covariance as defined by equation (29) in Stehman (2014)
    """
    return ((y_indicator - y_indicator.mean()) * (x_indicator - x_indicator.mean()) / (len(y_indicator) - 1)).sum()


def add_missing_classes(result_df: pd.DataFrame, all_row_classes: list,
                        confusion_matrix_type: ConfusionMatrixType) -> pd.DataFrame:
    """
    Adds any categorical class rows that were not obtained during raster value extraction
    """
    # Add empty row for each missing class category
    for row_class in all_row_classes:
        if row_class not in result_df.index:
            result_df.loc[row_class] = None

    # If confusion matrix type is accuracy, sort rows using the lower bounds from the labels
    sorted_index = None
    if confusion_matrix_type == ConfusionMatrixType.Accuracy:
        sorted_index = sorted(result_df.index, key=sort_accuracy_matrix_label)

    # If confusion matrix is count / weighted, add missing indexes as columns and sort columns while excluding 'Total'
    elif confusion_matrix_type == ConfusionMatrixType.Count or confusion_matrix_type == ConfusionMatrixType.Weighted:
        sorted_index = sorted([c for c in result_df.index if c != 'Total'], key=sort_accuracy_matrix_label) + ['Total']
        for row_value in all_row_classes:
            if row_value not in result_df.columns:
                result_df[row_value] = None
        result_df = result_df.loc[:, sorted_index]

    # Sort all rows by sorting index
    if sorted_index:
        result_df = result_df.loc[sorted_index, :]

    # Fill null values / set data type depending on confusion matrix type
    if confusion_matrix_type == ConfusionMatrixType.Count:
        result_df = result_df.fillna(0)
        result_df = result_df.astype('int64')
    if confusion_matrix_type == ConfusionMatrixType.Weighted:
        result_df = result_df.fillna(np.nan)

    return result_df


def sort_accuracy_matrix_label(label: str | int) -> float:
    """
    Converts a bin label such as '5', '5.5', '>10–20' or '>10.5–20' into a float for sorting, using the numeric value or lower bound
    Labels that don’t match an expected pattern are placed at the end
    """
    label_str = str(label)
    # Match single number, e.g. '5' or '0.34'
    if re.fullmatch(r'\d+(\.\d+)?', label_str):
        return float(label_str)

    # Match ranges e.g. >10–20 or >=10.5-20.2 and extract the lower bound
    match = re.match(r'(?:>|>=)(\d+(\.\d+)?)[–-](\d+(\.\d+)?)', label_str)
    if match:
        return float(match.group(1))

    # Put unmatched labels at the end
    return float('inf')


def calculate_overall_accuracy_and_margin_of_error(confusion_matrix_weighted_df: pd.DataFrame,
                                                   confusion_matrix_count_df: pd.DataFrame,
                                                   validation_gdf: pd.DataFrame, map_column: str, val_column: str,
                                                   weight_column: str, estimator_method: EstimatorMethod
                                                   ) -> pd.DataFrame:
    """
    Calculate overall accuracy and margin of error and return in a DataFrame
    """
    overall_accuracy = calculate_overall_accuracy(confusion_matrix_weighted_df)

    if estimator_method == EstimatorMethod.RatioEstimator:
        overall_accuracy_margin_of_error = calculate_overall_accuracy_standard_error_ratio_estimator(validation_gdf, map_column,
                                                                                                     val_column, weight_column) * Z_SCORE
    elif estimator_method == EstimatorMethod.StratifiedEstimator:
        overall_accuracy_margin_of_error = calculate_overall_accuracy_standard_error_stratified_estimator(confusion_matrix_weighted_df,
                                                                                                          confusion_matrix_count_df) * Z_SCORE
    else:
        raise ValueError(f"Unexpected estimator method: {estimator_method}")

    return pd.DataFrame({
        'overall_accuracy': [overall_accuracy],
        'overall_accuracy_margin_of_error': [overall_accuracy_margin_of_error]
    }, index=[''])


def calculate_overall_accuracy(confusion_matrix_weighted_df: pd.DataFrame) -> float:
    """
    Calculate the overall accuracy following equation (2) with indicator defined in equation (12) in Stehman (2014)
    """
    overall_accuracy = 0
    for column in confusion_matrix_weighted_df.columns:
        if column != TOTAL_COLUMN and column in confusion_matrix_weighted_df.index:
            diag_value = confusion_matrix_weighted_df.at[column, column]
            if not np.isnan(diag_value):
                overall_accuracy += diag_value

    overall_accuracy /= confusion_matrix_weighted_df.at[TOTAL_COLUMN, TOTAL_COLUMN]

    return overall_accuracy


def calculate_overall_accuracy_standard_error_ratio_estimator(validation_gdf: pd.DataFrame, map_column: str,
                                                              val_column: str, weight_column: str) -> float:
    """
    Calculate standard error for the overall accuracy using the definition of the variance estimator for a mean,
    equation (25) in Stehman (2014). The finite population correction (fpc) term has been removed from the calculation
    as the sampling frame method used often gives low or zero fpc.
    """
    variance = 0
    total_population_size = 0
    for stratum, stratum_validation_gdf in validation_gdf.groupby(SAMPLE_STRATA):
        stratum_sample_size = len(stratum_validation_gdf)
        stratum_weight = stratum_validation_gdf.iloc[0][weight_column]
        stratum_population_size = stratum_sample_size * stratum_weight
        total_population_size += stratum_population_size

        # Define indicators depending on accuracy
        y_indicator = stratum_validation_gdf[map_column] == stratum_validation_gdf[val_column]

        # Calculate sample variances for the variance estimator
        y_sample_variance = calculate_stratum_indicator_sample_variance(y_indicator)

        # Add stratum addend to variance estimator
        variance += stratum_population_size ** 2 * y_sample_variance / stratum_sample_size

    variance = (1 / total_population_size ** 2) * variance
    standard_error = variance ** 0.5

    return standard_error


def calculate_overall_accuracy_standard_error_stratified_estimator(confusion_matrix_weighted_df: pd.DataFrame,
                                                                   confusion_matrix_count_df: pd.DataFrame) -> float:
    """
    Calculate standard error for the overall accuracy using equation (5) in Olofsson et al. (2014)
    """
    total_population = confusion_matrix_weighted_df.at[TOTAL_COLUMN, TOTAL_COLUMN]
    variance = 0

    # Loop through all map values
    map_values = [row for row in confusion_matrix_weighted_df.index if row != 'Total']
    for map_val in map_values:
        # Ignore classes where no matching values as user's accuracy is nan
        if np.isnan(confusion_matrix_weighted_df.loc[map_val, map_val]):
            continue

        # Calculate user accuracy and variance for map value
        user_accuracy = calculate_accuracy(confusion_matrix_weighted_df.loc[map_val, :])
        num_samples = confusion_matrix_count_df.at[map_val, TOTAL_COLUMN]
        # Ignore classes with one or less sample
        if num_samples <= 1:
            continue
        user_accuracy_variance = user_accuracy * (1 - user_accuracy) / (num_samples - 1)

        # Get the proportion of area for class
        # NOTE: equivalent to the map population for class divided by total population, see Table 6 in Olofsson
        w_i = confusion_matrix_weighted_df.at[map_val, TOTAL_COLUMN] / total_population

        # Calculate variance using map value user variance and weight, and add to total
        variance += (w_i ** 2) * user_accuracy_variance

    # Return standard error
    standard_error = variance ** 0.5
    return standard_error


def create_output_files(result_df: pd.DataFrame, confusion_matrix_type: ConfusionMatrixType, display_name_base: str,
                        validation_type: str, product_layer_name: str, group_name: str, clms_vse_repo: ClmsVseRepo,
                        files_created_num: Counter, step_id: int):
    """
    Create CSV and PNG files from DataFrame
    """
    # Set CSV title and create
    csv_title = f'{validation_type} - {product_layer_name} - {group_name} ({confusion_matrix_type.name})'
    create_output_csv(result_df, display_name_base, clms_vse_repo, files_created_num, step_id, csv_title)

    # Set plot title and create
    plot_title = f'{product_layer_name} - {group_name}'
    create_output_png(result_df, confusion_matrix_type, display_name_base, clms_vse_repo, files_created_num, step_id,
                      plot_title)


def create_output_csv(result_df: pd.DataFrame, display_name_base: str, clms_vse_repo: ClmsVseRepo,
                      files_created_num: Counter, step_id: int, csv_title: str):
    """
    Remap columns into acronyms for fitting in reports, export to CSV and record to database.
    """
    # Save as CSV
    filepath = utils.create_internal_data_s3_filepath()
    logger.info("Saving table as CSV: %s", filepath)

    # Create a CSV-specific dataframe, and rename columns + rows where appropriate
    field_map = {
        'user_accuracy': 'UA [%]',
        'producer_accuracy': 'PA [%]',
        'overall_accuracy': 'OA [%]',
        'user_accuracy_margin_of_error': 'MoE [%]',
        'producer_accuracy_margin_of_error': 'MoE [%]',
        'overall_accuracy_margin_of_error': 'MoE [%]',
        'f1_score': 'F1 Score [%]',
    }
    csv_df = result_df.rename(columns=field_map, index=field_map)

    # Multiply values of only percentage columns by 100
    for col in csv_df.columns.unique():
        if '%' in str(col):
            csv_df[col] = csv_df[col].mul(100)

    # Multiply values of only percentage rows by 100
    for row in csv_df.index.unique():
        if '%' in str(row):
            csv_df.loc[row] = csv_df.loc[row].mul(100)

    # Write to file
    with filepath.open('w', newline='') as out_csv:
        out_csv.write(csv_title + '\n')
        csv_df.to_csv(out_csv, float_format='%.1f')

    # Add record to database
    display_name = f'{FileType.OutputCsv.name}_{display_name_base}.csv'
    clms_vse_repo.insert_step_file(step_id, FileType.OutputCsv, filepath, display_name)
    files_created_num['csv'] += 1


def create_output_png(result_df: pd.DataFrame, confusion_matrix_type: ConfusionMatrixType, display_name_base: str,
                      clms_vse_repo: ClmsVseRepo, files_created_num: Counter, step_id: int, plot_title: str):
    """
    Creates PNG tables for displaying in CLMS
    """
    # Save as PNG
    with tempfile.TemporaryDirectory() as tmp_dir:
        filepath = utils.create_internal_data_s3_filepath()
        logger.info("Saving table as PNG: %s", filepath)

        tmp_file = os.path.join(tmp_dir, filepath.name)

        if confusion_matrix_type == ConfusionMatrixType.Accuracy:
            create_accuracy_table_plot(result_df, tmp_file, plot_title)
        elif confusion_matrix_type == ConfusionMatrixType.Count:
            create_confusion_matrix_plot(result_df, tmp_file, plot_title, confusion_matrix_type)
        elif confusion_matrix_type == ConfusionMatrixType.Weighted:
            create_confusion_matrix_plot(result_df, tmp_file, plot_title, confusion_matrix_type)
        else:
            raise ValueError(f"Unexpected confusion matrix type: {confusion_matrix_type}")

        # Upload to VSE internal data bucket
        filepath.upload_from(tmp_file)

        # Add record to database
        display_name = f'{FileType.OutputPng.name}_{display_name_base}.png'
        clms_vse_repo.insert_step_file(step_id, FileType.OutputPng, filepath, display_name)
        files_created_num['png'] += 1


def create_confusion_matrix_plot(table_df: pd.DataFrame, filepath: str, plot_title: str,
                                 confusion_matrix_type: ConfusionMatrixType):
    """
    Create and output count confusion matrix as PNG
    """
    fig, ax = create_figure(table_df)

    # Rename accuracy rows
    index_map = {
        'producer_accuracy': "Producer's accuracy",
        'user_accuracy': "User's accuracy"
    }
    table_df = table_df.rename(index=index_map)

    # Remove index name
    table_df.index.name = ''

    # Format cells to 4dp. to allow for percentages to then be multiplied by 100 with 2dp acccuracy
    def cell_formatter(val: float) -> str:
        """
        String formatting using float with two decimals except NaN returns 'N/A'. Use 4dp to preserve
        2dp when multiplying percentages by 100 (0.7565 -> 75.65%, instead of 0.76 -> 76%)
        """
        if np.isnan(val):
            return ''
        else:
            return f'{val:.4f}'

    # Coerce index and columns to integer
    # NOTE: Coercing index seems to rename index to 'index'
    table_df.columns = coerce_axis_labels_to_int(table_df.columns)
    table_df.index = coerce_axis_labels_to_int(table_df.index)
    table_df.index.name = ''

    # Format cell values in all columns
    column_definitions = [
        ColumnDefinition(
            name=col,
            formatter=cell_formatter,
        )
        for i, col in enumerate(table_df.columns)
    ]

    # Make index column bigger and add index column divider
    column_definitions.append(
        ColumnDefinition(
            name='',
            border='right',
            width=1.1
        )
    )

    # Create table
    table = Table(
        table_df,
        column_definitions=column_definitions,
        row_dividers=False,
        ax=ax,
        col_label_divider_kw={'linewidth': 1, 'linestyle': '-', 'color': utils.EC_BLUE},
        column_border_kw={'linewidth': 1, 'linestyle': '-', 'color': utils.EC_BLUE},
        odd_row_color=utils.EC_BLUE,
        cell_kw={'alpha': 0.2},
        textprops={'ha': 'center', 'va': 'center', 'color': utils.EC_BLUE}
    )

    # Highlight cells where column index equals row index
    # NOTE: should be the diagonal most of the time but this caters for edge cases with missing values
    indices = []
    for col in table_df.columns:
        if col in table_df.index:
            col_ind = table_df.columns.get_loc(col)
            row_ind = table_df.index.get_loc(col)
            indices.append((row_ind, col_ind))
    for i, j in indices:
        table.cells[(i, j + 1)].rectangle_patch.set_facecolor(utils.CLMS_GREEN)
        table.cells[(i, j + 1)].rectangle_patch.set_alpha(0.6)

    # Add line below Total to split accuracies
    # NOTE: based on footer divider function
    #       https://github.com/znstrider/plottable/blob/master/plottable/table.py#L272
    ind, row = list(table.rows.items())[-2]
    x0, x1 = row.get_xrange()
    ax.plot([x0, x1], [ind, ind])

    # Format values to int or percentage
    for ind, row in table.rows.items():
        for cell in row.cells[1:]:
            current_text = cell.text.get_text()

            # If no data, convert to 'N/A' for accuracy measurements only
            if current_text == '':
                if cell.row_idx >= len(table.rows.items()) - 2:
                    new_text = 'N/A'
                    cell.text.set_text(new_text)

            # If contains data, set display type based on confusion matrix type
            else:
                if cell.row_idx < len(table.rows.items()) - 2:

                    # If count confusion matrix, set all cells not in last 2 rows to integer
                    if confusion_matrix_type == ConfusionMatrixType.Count:
                        new_text = f'{int(float(current_text))}'
                        cell.text.set_text(new_text)

                     # If weighted confusion matrix, set all cells not in last 2 rows to 2dp. float
                    elif confusion_matrix_type == ConfusionMatrixType.Weighted:
                        new_text = f'{float(current_text):.2f}'
                        cell.text.set_text(new_text)

                else:
                    # If in last 2 rows, convert to percentage with 2dp
                    new_text = f'{float(current_text):.2%}'
                    cell.text.set_text(new_text)

    # Add titles as annotation
    plt.annotate('Val', (0.5, 0.88), xycoords='figure fraction', fontsize='x-large', color=utils.EC_BLUE,
                 horizontalalignment='center')
    plt.annotate('Map', (0.06, 0.4), xycoords='figure fraction', rotation='vertical', fontsize='x-large',
                 color=utils.EC_BLUE, horizontalalignment='center')

    # Add title to plot
    plt.annotate(plot_title, (0.5, 0.95), xycoords='figure fraction', fontsize='xx-large', color=utils.EC_BLUE,
                 horizontalalignment='center')

    # Save table to file
    plt.tight_layout()
    plt.savefig(filepath, format='png')


def create_accuracy_table_plot(table_df: pd.DataFrame, filepath: str, plot_title: str):
    """
    Create and output table as PNG
    """
    fig, ax = create_figure(table_df)

    # Rename columns
    column_map = {
        'user_accuracy': "User's accuracy",
        'producer_accuracy': "Producer's accuracy",
        'user_accuracy_margin_of_error': "User's accuracy\nMargin of error",
        'producer_accuracy_margin_of_error': "Producer's accuracy\nMargin of error",
        'f1_score': 'F1-score',
        'overall_accuracy': 'Overall accuracy',
        'overall_accuracy_margin_of_error': 'Overall accuracy\nMargin of error'
    }
    table_df = table_df.rename(columns=column_map)

    def cell_formatter_float(val: float) -> str:
        """
        String formatting using float with two decimals except NaN returns empty string
        """
        if np.isnan(val):
            return 'N/A'
        else:
            return f'{val:.2f}'

    def cell_formatter_percent(val: float) -> str:
        """
        String formatting using float with two decimals except NaN returns empty string
        """
        if np.isnan(val):
            return 'N/A'
        else:
            return f'{val:.2%}'

    # Define columns
    column_definitions = [
        ColumnDefinition(
            name=col,
            border='left' if i == 0 else None,
            formatter=cell_formatter_float if col == 'F1-score' else cell_formatter_percent
        )
        for i, col in enumerate(table_df.columns)
    ]
    column_definitions.append(
        ColumnDefinition(
            name='',
            width=0.5
        )
    )

    # Remove index name
    table_df.index.name = ''

    # Create table
    Table(
        table_df,
        column_definitions=column_definitions,
        row_dividers=False,
        ax=ax,
        col_label_divider_kw={'linewidth': 1, 'linestyle': '-', 'color': utils.EC_BLUE},
        column_border_kw={'linewidth': 1, 'linestyle': '-', 'color': utils.EC_BLUE},
        odd_row_color=utils.EC_BLUE,
        cell_kw={'alpha': 0.2},
        textprops={'ha': 'center', 'va': 'center', 'color': utils.EC_BLUE}
    )

    # Add title to plot
    plt.annotate(plot_title, (0.5, 0.93), xycoords='figure fraction', fontsize='xx-large', color=utils.EC_BLUE,
                 horizontalalignment='center')

    # Save table to file
    plt.tight_layout()
    plt.savefig(filepath, format='png')


def create_figure(table_df: pd.DataFrame) -> (plt.Figure, plt.Axes):
    """
    Create figure with size depending on table dimensions
    """
    # Set size depending on number of rows and columns for readability
    width = (max(len(table_df.columns), 4) + 2) * 1.4
    height = (max(len(table_df.index), 4) + 2) * 0.6

    fig, ax = plt.subplots(figsize=(width, height))

    return fig, ax


def create_overall_accuracy_table(clms_vse_repo: ClmsVseRepo, job_id: int, step_id: int, validation_type: str,
                                  scenario: ValidationScenario, confusion_matrix_type: ConfusionMatrixType,
                                  val_column: str, weight_column: str, group_column: str,
                                  validation_gdf: geopandas.GeoDataFrame, product_layer_name: str,
                                  files_created_num: Counter, estimator_method: EstimatorMethod, all_row_classes: list
                                  ) -> pd.DataFrame:
    """
    Concatenates all accuracy / margin of error tables into one overall table
    """
    # Create blank concatenated overall table
    concatenated_overall_table = pd.DataFrame(
        columns=['group_name', 'overall_accuracy', 'overall_accuracy_margin_of_error']
    )

    # If no grouping necessary, add a placeholder group column to sort by
    if group_column is None:
        validation_gdf['group'] = scenario.name
        group_column = 'group'

    display_name_base = f'{job_id}_{validation_type}_{scenario.name}_Overall_{confusion_matrix_type.name}'

    dfs_to_concat = [concatenated_overall_table]

    # Iterate through each accuracy group
    for group_name, group_validation_gdf in validation_gdf.groupby(by=group_column):

        # Calculate confusion matrix and accuracy / margin of error for the group
        logger.info("Processing scenario: %s", group_name)
        confusion_matrix_weighted_df = create_weighted_confusion_matrix(group_validation_gdf, val_column, weight_column)
        confusion_matrix_weighted_df = add_missing_classes(confusion_matrix_weighted_df, all_row_classes,
                                                           confusion_matrix_type=ConfusionMatrixType.Weighted)

        confusion_matrix_count_df = create_count_confusion_matrix(group_validation_gdf, val_column)
        confusion_matrix_count_df = add_missing_classes(confusion_matrix_count_df, all_row_classes,
                                                        confusion_matrix_type=ConfusionMatrixType.Count)

        group_overall_table = calculate_overall_accuracy_and_margin_of_error(confusion_matrix_weighted_df,
                                                                             confusion_matrix_count_df,
                                                                             group_validation_gdf, utils.MAP_COLUMN,
                                                                             val_column, weight_column, estimator_method)

        # Append the group's overall accuracy to the list of dataframes to concatenate
        group_overall_table['group_name'] = group_name
        dfs_to_concat.append(group_overall_table)

    # Concatenate dataframes
    concatenated_overall_table = pd.concat(dfs_to_concat, ignore_index=True)

    rename_column = scenario.value
    if group_column == 'group':
        rename_column = None
    concatenated_overall_table.rename(columns={'group_name': rename_column}, inplace=True)

    concatenated_overall_table.set_index(rename_column, inplace=True)

    # Create output spreadsheet and table image
    create_output_files(concatenated_overall_table, confusion_matrix_type,
                        display_name_base, validation_type, product_layer_name, 'Overall',
                        clms_vse_repo, files_created_num, step_id)

    return concatenated_overall_table


def coerce_axis_labels_to_int(labels: list[int | float | str]) -> list[int | str]:
    """
    Coerce float or string index/column labels to int where possible.
    """
    def coerce_label(label: int | float | str) -> int | str:
        if isinstance(label, float) and label.is_integer():
            return int(label)
        if isinstance(label, str):
            try:
                float_val = float(label)
                if float_val.is_integer():
                    return int(float_val)
            except ValueError:
                pass
        return label

    return [coerce_label(c) for c in labels]


def convert_weight_column(validation_gdf: pd.DataFrame, weight_column: str) -> pd.DataFrame:
    """
    Convert the weight column to float.
    Raises an error if any value cannot be converted.
    """
    try:
        validation_gdf[weight_column] = pd.to_numeric(
            validation_gdf[weight_column],
            errors="raise"
        )
    except ValueError:
        raise ClmsVseException(
            f"Failed to convert weight column '{weight_column}' to float. Ensure all values are numeric."
        )

    return validation_gdf
