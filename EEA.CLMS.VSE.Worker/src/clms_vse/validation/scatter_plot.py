"""
Create scatter plots for continuous validation data

The scenario defines how the results are aggregated, e.g. EEA38 returns results for whole dataset,
BGR for each Biogeographical region, VA for each Validation Area.
"""
from collections import Counter
import os
import tempfile

import geopandas
from logzero import logger
import matplotlib.pyplot as plt
import numpy as np
from numpy.polynomial.polynomial import Polynomial
import pandas as pd
from plottable import ColumnDefinition, Table

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.file_type import FileType, VALIDATION_TYPE_MAPPING
from clms_vse.validation import utils
from clms_vse.validation.clms_vse_exception import ClmsVseException
from clms_vse.validation.product_layer import ProductLayer, PRODUCT_LAYER_EXCLUDED_VALUES
from clms_vse.validation.validation_scenario import ValidationScenario, SCENARIO_PARAMETERS_MAPPING


def main(job_id: int, step_id: int, scenario: str) -> tuple[bool, None | str]:
    """
    Create scatter plots for scenario
    """
    logger.info("--- Create scatter plot: scenario %s ---", scenario)

    # Convert scenario to enum
    scenario = ValidationScenario(scenario)
    scenario_parameters = SCENARIO_PARAMETERS_MAPPING[scenario]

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

    # Get the product layer name
    logger.info("Retrieving the product layer name from database")
    product_layer_name = clms_vse_repo.get_job_product_layer_name(job_id)

    # Get excluded values for product layer if defined
    logger.info("Getting excluded values for product layer")
    product_layer = ProductLayer(product_layer_name)
    if product_layer not in PRODUCT_LAYER_EXCLUDED_VALUES:
        raise ClmsVseException(f"Excluded values not defined for product layer: {product_layer.value}")
    excluded_values = PRODUCT_LAYER_EXCLUDED_VALUES[product_layer]

    # Check files exist
    logger.info("Checking input files are valid")
    expected_columns = [utils.MAP_COLUMN, val_column, scenario_parameters.weight_column]
    if scenario_parameters.group_column is not None:
        expected_columns.append(scenario_parameters.group_column)
    utils.check_validation_files_are_valid(validation_filepaths.values(), expected_columns)

    files_created_num = Counter()
    try:
        for file_type, validation_filepath in validation_filepaths.items():
            # Read file
            validation_gdf = geopandas.read_file(validation_filepath)

            # Remove any rows with excluded values either in Map or Val columns, they should not appear in analysis
            validation_gdf = validation_gdf.loc[(~validation_gdf[[val_column, utils.MAP_COLUMN]].isin(excluded_values)).all(axis=1)]

            # Remove any rows where Map value is NaN, meaning the extraction had too few values for calculating the mean
            validation_gdf = validation_gdf.loc[~validation_gdf[utils.MAP_COLUMN].isna()]

            # Store data for regression details per group
            regression_details = []

            # Create scatter plot per group
            validation_type = VALIDATION_TYPE_MAPPING[file_type]
            display_name_base = f'{job_id}_{validation_type}_{scenario.name}'
            if scenario_parameters.group_column is not None:
                for group_name, group_validation_gdf in validation_gdf.groupby(scenario_parameters.group_column):
                    logger.info("Processing scenario: %s", group_name)
                    detail_series = process_validation_data(clms_vse_repo, job_id, step_id, validation_type, scenario,
                                                            group_validation_gdf, val_column,
                                                            scenario_parameters.weight_column, group_name,
                                                            product_layer_name, files_created_num)
                    regression_details.append(detail_series)
            else:
                detail_series = process_validation_data(clms_vse_repo, job_id, step_id, validation_type, scenario,
                                                        validation_gdf, val_column, scenario_parameters.weight_column,
                                                        scenario.name, product_layer_name, files_created_num)
                regression_details.append(detail_series)

            # Save regression details as CSV
            regression_details_df = pd.DataFrame(regression_details)
            regression_details_df['n'] = regression_details_df['n'].astype(int)
            filepath = utils.create_internal_data_s3_filepath()
            logger.info("Saving table as CSV: %s", filepath)
            regression_details_df.to_csv(str(filepath), index=False)

            # Add record to database
            display_name = f'{FileType.OutputCsv.name}_{display_name_base}_RegressionDetails.csv'
            clms_vse_repo.insert_step_file(step_id, FileType.OutputCsv, filepath, display_name)
            files_created_num['csv'] += 1

            # Save as PNG
            with tempfile.TemporaryDirectory() as tmp_dir:
                filepath = utils.create_internal_data_s3_filepath()
                logger.info("Saving table as PNG: %s", filepath)

                tmp_file = os.path.join(tmp_dir, filepath.name)

                plot_title = f'{product_layer_name} - {scenario.name}'
                if scenario.name == ValidationScenario.EEA38:
                    plot_title = f'{product_layer_name}'
                create_regression_details_table_plot(regression_details_df, tmp_file, plot_title)

                # Upload to VSE internal data bucket
                filepath.upload_from(tmp_file)

                # Add record to database
                display_name = f'{FileType.OutputPng.name}_{display_name_base}_RegressionDetails.png'
                clms_vse_repo.insert_step_file(step_id, FileType.OutputPng, filepath, display_name)
                files_created_num['png'] += 1

    except:
        # Try-except only to ensure activity for created files is recorded in finally even if step not fully completed
        raise

    finally:
        if files_created_num.total() > 0:
            # Add single activity to record total number of created files
            clms_vse_repo.insert_step_activity(step_id, ActivityType.ObjectCreated,
                                               f'{files_created_num.total()} files created: {files_created_num['csv']} '
                                               f'CSV, {files_created_num['png']} PNG')

    logger.info("--- End ---")

    return True, None


def process_validation_data(clms_vse_repo: ClmsVseRepo, job_id: int, step_id: int, validation_type: str,
                            scenario: ValidationScenario, validation_gdf: geopandas.GeoDataFrame, val_column: str,
                            weight_column: str, group_name: str | None, product_layer_name: str,
                            files_created_num: Counter):
    """
    Process validation data to generate scatter plot and return regression details
    """
    # Create regression for data
    regression_polynomial = calculate_weighted_linear_regression(validation_gdf, val_column, utils.MAP_COLUMN,
                                                                 weight_column)

    # Calculate R squared
    r_squared = calculate_r_squared(validation_gdf, val_column, utils.MAP_COLUMN, weight_column, regression_polynomial)

    with tempfile.TemporaryDirectory() as tmp_dir:
        filepath = utils.create_internal_data_s3_filepath()
        logger.info("Saving scatter plot as PNG: %s", filepath)

        tmp_file = os.path.join(tmp_dir, filepath.name)

        # Create scatter plot with point and regression line
        plot_title = f'{product_layer_name} - {group_name}'
        if scenario == ValidationScenario.EEA38:
            plot_title = f'{product_layer_name}'
        create_scatter_plot(validation_gdf, val_column, utils.MAP_COLUMN, weight_column, regression_polynomial,
                            r_squared, tmp_file, plot_title)

        # Upload to VSE internal data bucket
        filepath.upload_from(tmp_file)

        # Add record to database
        display_name_base = f'{job_id}_{validation_type}_{scenario.name}_{group_name}'
        if scenario == ValidationScenario.EEA38:
            display_name_base = f'{job_id}_{validation_type}_{scenario.name}'

        display_name = f'{FileType.OutputPng.name}_{display_name_base}.png'
        clms_vse_repo.insert_step_file(step_id, FileType.OutputPng, filepath, display_name)
        files_created_num['png'] += 1

    # Get the polynomial coefficients
    polynomial_coefficients = regression_polynomial.convert().coef

    # Return row for summary table
    return pd.Series(
        [len(validation_gdf), r_squared, polynomial_coefficients[1], polynomial_coefficients[0]],
        index=['n', 'r_squared', 'slope', 'intercept'],
        name=group_name
    )


def calculate_weighted_linear_regression(validation_gdf: geopandas.GeoDataFrame, val_column: str, map_column: str,
                                         weight_column: str) -> np.polynomial.Polynomial:
    """
    Calculate the weight linear regression for the validation dataset
    """
    polynomial = Polynomial.fit(validation_gdf[val_column], validation_gdf[map_column], deg=1,
                                w=validation_gdf[weight_column])
    return polynomial


def calculate_r_squared(validation_gdf: geopandas.GeoDataFrame, val_column: str, map_column: str, weight_column: str,
                        polynomial: Polynomial):
    """
    Calculate the coefficient of determination, namely R squared, using the sum of squares method
    For discussion around implementation for weighted least squares, see:
        https://stats.stackexchange.com/a/444532
        https://stats.stackexchange.com/a/375752
    """
    predicted_values = validation_gdf[val_column].map(polynomial)
    weighted_observed_mean = (validation_gdf[map_column] * validation_gdf[weight_column]).sum() / validation_gdf[weight_column].sum()

    ss_residual = (validation_gdf[weight_column] * (validation_gdf[map_column] - predicted_values) ** 2).sum()
    ss_total = (validation_gdf[weight_column] * (validation_gdf[map_column] - weighted_observed_mean) ** 2).sum()
    r_squared = 1 - ss_residual / ss_total

    return r_squared


def create_scatter_plot(validation_gdf: geopandas.GeoDataFrame, val_column: str, map_column: str, weight_column: str,
                        polynomial: np.polynomial.Polynomial, r_squared: float, filepath: str, plot_title: str):
    """
    Create scatter plot for validation dataset, plot regression line and annotate with r-squared
    """
    fig, ax = plt.subplots(figsize=(5, 5.5))

    min_marker_size = 10
    max_marker_size = 40
    min_weight = validation_gdf[weight_column].min()
    max_weight = validation_gdf[weight_column].max()
    if min_weight != max_weight:
        marker_sizes = (validation_gdf[weight_column] - min_weight) / (max_weight - min_weight) * (
                max_marker_size - min_marker_size) + min_marker_size
    else:
        marker_sizes = [max_marker_size] * len(validation_gdf)

    # Set minimum and maximum extents and plot ideal line
    min_axis_value = polynomial.domain.min()
    max_axis_value = polynomial.domain.max()
    ax.set_xlim(min_axis_value, max_axis_value)
    ax.set_ylim(min_axis_value, max_axis_value)
    ax.plot([min_axis_value, max_axis_value], [min_axis_value, max_axis_value], color=utils.EC_BLUE, label='Ideal line')

    # Add scatter plot points
    ax.scatter(validation_gdf[val_column], validation_gdf[map_column], s=marker_sizes, alpha=0.5, color=utils.CLMS_DOLPHIN)

    # Add regression line in front of points
    x_pol, y_pol = polynomial.linspace()
    ax.plot(x_pol, y_pol, color=utils.CLMS_ORANGE, label='Regression line')

    # Add title and change colours for consistency with tables
    ax.set_xlabel('Val', fontsize='x-large', color=utils.BLACK)
    ax.set_ylabel('Map', fontsize='x-large', color=utils.BLACK)
    plt.suptitle(plot_title, fontsize='xx-large', color=utils.BLACK)

    # Add r-squared value to plot
    plt.title(f'R2 = {r_squared:.4f}', fontsize='large', color=utils.BLACK)

    # Show legend
    plt.legend(frameon=True, edgecolor=utils.EC_BLUE)

    for spine in ax.spines.values():
        spine.set_color(utils.EC_BLUE)
    ax.tick_params(axis='x', colors=utils.BLACK)
    ax.tick_params(axis='y', colors=utils.BLACK)

    # Save table to file
    plt.tight_layout()
    plt.savefig(filepath, format='png')


def create_regression_details_table_plot(table_df: pd.DataFrame, filepath: str, plot_title: str):
    """
    Create and output table as PNG
    """
    fig, ax = plt.subplots(figsize=(10, 6))

    # Rename columns
    column_map = {
        'r_squared': 'R2',
        'slope': 'Slope',
        'intercept': 'Intercept'
    }
    table_df = table_df.rename(columns=column_map)

    # Define columns
    column_definitions = [
        ColumnDefinition(
            name=col,
            border='left' if i == 0 else None,
            formatter=None if col == 'n' else '{:.4f}'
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
    plt.annotate(plot_title, (0.5, 0.9), xycoords='figure fraction', fontsize='xx-large', color=utils.EC_BLUE,
                 horizontalalignment='center')

    # Save table to file
    plt.tight_layout()
    plt.savefig(filepath, format='png')
