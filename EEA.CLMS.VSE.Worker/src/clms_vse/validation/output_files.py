"""
DOCSTRING TBC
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


def create_output_files(result_df: pd.DataFrame, confusion_matrix_type: ConfusionMatrixType, display_name_base: str,
                        validation_type: str, product_layer_name: str, group_name: str | None, clms_vse_repo: ClmsVseRepo,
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

        elif confusion_matrix_type == ConfusionMatrixType.GRAMDCount:
            create_gramd_confusion_matrix_plot(result_df, tmp_file, plot_title)
        elif confusion_matrix_type == ConfusionMatrixType.GRAMDAgreement:
            create_gramd_agreement_table_plot(result_df, tmp_file, plot_title)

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


def cell_formatter_float(val: float) -> str:
    """
    String formatting using float with two decimals except NaN returns empty string
    """
    if np.isnan(val):
        return 'N/A'
    else:
        return f'{val:.2f}'


def cell_formatter_integer(val: float) -> str:
    """
    String formatting using float with two decimals except NaN returns empty string
    """
    if np.isnan(val):
        return 'N/A'
    else:
        return f'{int(val)}'


def cell_formatter_percent(val: float) -> str:
    """
    String formatting using float with two decimals except NaN returns empty string
    """
    if np.isnan(val):
        return 'N/A'
    else:
        return f'{val:.2%}'


# Format cells to 4dp. to allow for percentages to then be multiplied by 100 with 2dp acccuracy
def cell_formatter_float_4dp(val: float) -> str:
    """
    String formatting using float with two decimals except NaN returns 'N/A'. Use 4dp to preserve
    2dp when multiplying percentages by 100 (0.7565 -> 75.65%, instead of 0.76 -> 76%)
    """
    if np.isnan(val):
        return ''
    else:
        return f'{val:.4f}'


def create_gramd_confusion_matrix_plot(table_df: pd.DataFrame, filepath: str, plot_title: str):
    """
    Create and output count confusion matrix as PNG
    """
    fig, ax = create_figure(table_df)

    # Coerce index and columns to integer
    # NOTE: Coercing index seems to rename index to 'index'
    table_df.columns = coerce_axis_labels_to_int(table_df.columns)
    table_df.index = coerce_axis_labels_to_int(table_df.index)
    table_df.index.name = 'index'

    # Format cell values in all columns
    column_definitions = [
        ColumnDefinition(
            name=col,
            formatter=cell_formatter_integer,
        )
        for i, col in enumerate(table_df.columns)
    ]

    # Make index column bigger and add index column divider
    column_definitions.append(
        ColumnDefinition(
            name='index',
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

    # Add line above Total
    # NOTE: based on footer divider function
    #       https://github.com/znstrider/plottable/blob/master/plottable/table.py#L272
    ind, row = list(table.rows.items())[-1]
    x0, x1 = row.get_xrange()
    ax.plot([x0, x1], [ind, ind])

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


def create_gramd_agreement_table_plot(table_df: pd.DataFrame, filepath: str, plot_title: str):
    """
    Create and output table as PNG
    """
    fig, ax = create_figure(table_df)

    # Define columns
    column_definitions = [
        ColumnDefinition(
            name=col,
            border='left' if i == 0 else None,
            formatter=cell_formatter_percent if col == 'Agreement [%]' else cell_formatter_integer
        )
        for i, col in enumerate(table_df.columns)
    ]
    column_definitions.append(
        ColumnDefinition(
            name='',
            width=0.5
        )
    )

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
