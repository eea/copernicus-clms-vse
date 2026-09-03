from copy import deepcopy
import os
from pathlib import Path

from cloudpathlib import CloudPath
import docx
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import RGBColor, Inches
import numpy as np
import pandas as pd
import pypandoc

from clms_vse.validation.confusion_matrix_type import ConfusionMatrixType
from clms_vse.validation.utils import REPORT_GREEN, REPORT_RED, REPORT_YELLOW
from clms_vse.validation.validation_scenario import ValidationScenario


def create_figure_document(report_tables: dict, scenario: ValidationScenario, validation_type: str,
                           confusion_matrix_type: ConfusionMatrixType, report_style_template: CloudPath,
                           tmp_dir: str) -> Document:
    """
    Compiles data tables into docx format and exports to file
    """
    table_title = f'{confusion_matrix_type.value.capitalize()} - {scenario.value} ({validation_type})'

    # Reset dataframe index for each report table
    for key, table_df in report_tables.items():
        format_dataframe_for_docx(table_df, confusion_matrix_type)

    # If EEA38 scenario, combine blind + plausibility tables
    if scenario == ValidationScenario.EEA38 and confusion_matrix_type == ConfusionMatrixType.Accuracy:
        table_subheadings = list(report_tables.keys())
        concat_df = extend_blind_plausibility_dfs(report_tables)

    # If BGR / VA scenario, combine groups vertically
    else:
        table_title = f'{confusion_matrix_type.value.capitalize()} - {scenario.value} ({validation_type})'
        table_subheadings = list(report_tables.keys())
        concat_df = append_scenario_group_dfs(report_tables, scenario, confusion_matrix_type)

    # Convert dataframe to initial docx file
    docx_path = os.path.join(tmp_dir, 'document.docx')
    data_docx = convert_dataframe_to_docx(concat_df, table_title, docx_path, tmp_dir, report_style_template)

    # Re-import the docx file and apply styling
    if confusion_matrix_type == ConfusionMatrixType.Accuracy or confusion_matrix_type == ConfusionMatrixType.GRAMDAgreement:
        data_docx = style_docx_accuracy(data_docx, table_subheadings, scenario)
    else:
        data_docx = style_docx_confusion_matrix(data_docx, table_subheadings, scenario, confusion_matrix_type)
    return data_docx


def format_dataframe_for_docx(data_df: pd.DataFrame, confusion_matrix_type: ConfusionMatrixType) -> pd.DataFrame:
    """
    Formats dataframe for docx by renaming columns and converting decimals to percentages
    """
    data_df.index.name = 'Map'
    data_df.reset_index(inplace=True)

    # If count / weighted, move user accuracy row to column and rename producer accuracy row
    if confusion_matrix_type == ConfusionMatrixType.Count or confusion_matrix_type == ConfusionMatrixType.Weighted:
        last_row = data_df.iloc[-1]
        data_df.drop(data_df.index[-1], inplace=True)
        data_df['user_accuracy'] = np.append(last_row.values[1:], np.nan)
        data_df['Map'] = data_df['Map'].replace({'producer_accuracy': 'PA [%]'})

    # Rename columns
    map_name = 'Product Class'
    if confusion_matrix_type == ConfusionMatrixType.Accuracy:
        is_overall_table = any('overall' in col.lower() for col in data_df.columns)
        if is_overall_table:
            map_name = 'Scenario'

    data_df.rename(columns={
        'Map': map_name,
        'overall_accuracy': 'OA [%]',
        'overall_accuracy_margin_of_error': 'OA MoE [%]',
        'user_accuracy': 'UA [%]',
        'user_accuracy_margin_of_error': 'UA MoE [%]',
        'producer_accuracy': 'PA [%]',
        'producer_accuracy_margin_of_error': 'PA MoE [%]',
        'f1_score': 'F1 Score [%]'
    }, inplace=True)

    # Multiply any percentage columns by 100
    for col in data_df.columns:
        if '%' in str(col):
            data_df[col] = pd.to_numeric(data_df[col], errors='coerce') * 100
            data_df[col] = round(data_df[col], 1)

    # Multiply any percentage rows by 100 if count / weighted
    if confusion_matrix_type == ConfusionMatrixType.Count or confusion_matrix_type == ConfusionMatrixType.Weighted:
        mask = data_df.iloc[:, 0].str.contains('%', na=False)
        data_df.loc[mask, data_df.columns[1:]] *= 100
        data_df.loc[mask, data_df.columns[1:]] = round(data_df.loc[mask, data_df.columns[1:]], 1)

    return data_df


def extend_blind_plausibility_dfs(report_tables: dict) -> pd.DataFrame:
    """
    Creates one table from both blind + plausibility tables, extending onto the end as new columns
    """
    dataframes = []

    # For each scenario grouping, extend
    for i, (key, df) in enumerate(report_tables.items()):
        if i == 0:
            dataframes.append(df)
        else:
            dataframes.append(df.iloc[:, 1:])

    concatenated_df = pd.concat(dataframes, axis=1)
    return concatenated_df


def append_scenario_group_dfs(report_tables: dict, scenario: ValidationScenario, confusion_matrix_type: ConfusionMatrixType) -> pd.DataFrame:
    """
    Creates an extended table from all group scenarios, appending onto the end as new rows
    """
    dataframes = []

    # For each scenario grouping, insert the scenario + group name into new column and concatenate
    for i, (key, df) in enumerate(report_tables.items()):
        df.insert(0, scenario.value, key)
        dataframes.append(df)
    concatenated_df = pd.concat(dataframes, axis=0)

    if confusion_matrix_type == ConfusionMatrixType.Accuracy:
        is_overall_table = any('OA' in col for col in concatenated_df.columns)
        if is_overall_table:
            concatenated_df = concatenated_df.rename(columns={scenario.value: 'Validation Type', 'Scenario': scenario.value})

    return concatenated_df


def convert_dataframe_to_docx(df: pd.DataFrame, docx_title: str, docx_path: str, tmp_dir: str,
                              report_style_template: CloudPath | Path) -> Document:
    """
    Converts dataframe table to docx via markdown using pypandoc
    """
    # Output to markdown
    md_path = os.path.join(tmp_dir, 'markdown.md')
    df.to_markdown(md_path, index=False, floatfmt=".1f")

    # Add title to markdown
    with open(md_path, 'r', encoding='utf-8') as md_f:
        md_content = md_f.read()
        table_title = f'# {docx_title}\n\n\n'
        md_content = table_title + md_content

    # Save amended markdown
    with open(md_path, 'w', encoding='utf-8') as f:
        f.write(md_content)

    # Convert markdown to docx using pypandoc
    template_temp_path = os.path.join(tmp_dir, 'report_style_template.dotx')

    # If template exists, copy it to temp directory if CloudPath
    if report_style_template:
        if isinstance(report_style_template, CloudPath):
            report_style_template.copy(template_temp_path)
        else:
            template_temp_path = report_style_template

        # Convert to docx using the template
        pypandoc.convert_file(md_path, 'docx', format='md', outputfile=docx_path, extra_args=[f'--reference-doc={template_temp_path}'])

    # If no template, convert to docx with no formatting
    else:
        pypandoc.convert_file(md_path, 'docx', format='md', outputfile=docx_path)

    # Open docx using python-docx and return
    doc = Document(docx_path)
    return doc


def style_docx_confusion_matrix(document: Document, table_subheadings: list, scenario: ValidationScenario,
                                confusion_matrix_type: ConfusionMatrixType):
    """
    Sequence through and apply a set of styling and formatting rules for count / weight confusion matrix tables
    """
    # Construct table
    for table in document.tables:
        for i, column in enumerate(table.columns):

            # Loop through columns
            for j, cell in enumerate(column.cells):
                text = cell.text.strip().replace(',', '')

                # Replace decimals with integers and right-align
                if i < len(table.columns)-1 and j < len(column.cells)-1:

                    if confusion_matrix_type == ConfusionMatrixType.Count:
                        if '%' not in table.columns[1].cells[j].text:
                            if text.replace('.', '', 1).isdigit():
                                cell.text = str(int(float(text)))

                if i > 1:
                    cell.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.RIGHT
                else:
                    cell.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.CENTER

                # Replace 0 / NaN values with empty temp
                if text == '0' or text == '0.0' or text == 'nan':
                    cell.text = ''

        # Format first column width
        for row in table.rows:
            row.cells[0].width = Inches(0.5)

        # Add subheading row for validation data title
        table.add_row()
        table.rows[0]._tr.addprevious(table.rows[-1]._tr)
        merged_cell = table.columns[2].cells[0].merge(table.columns[len(table.columns) - 3].cells[0])
        merged_cell.text = 'Validation data'

        # Merge cells in top row
        cells_to_merge = (
            (table.columns[len(table.columns) - 1].cells[0], table.columns[len(table.columns) - 2].cells[0], ['top', 'right']),
            (table.columns[0].cells[0], table.columns[1].cells[0], ['top', 'left', 'bottom'])
        )

        for cells in cells_to_merge:
            merged_cell = cells[0].merge(cells[1])
            shd = OxmlElement('w:shd')
            shd.set(qn('w:val'), 'clear')
            shd.set(qn('w:fill'), 'FFFFFF')
            merged_cell._tc.get_or_add_tcPr().append(shd)
            borders = OxmlElement('w:tcBorders')

            for side in cells[2]:
                border = OxmlElement(f'w:{side}')
                border.set(qn('w:val'), 'nil')
                borders.append(border)
            merged_cell._tc.get_or_add_tcPr().append(borders)

        # Merge grouping column
        for group_index, group_name in enumerate(table_subheadings):
            subheading_row_height = int(len(table.rows) - 2) / len(table_subheadings)
            start = int(2 + group_index * subheading_row_height)
            end = int(start + subheading_row_height - 1)
            merged_cell = table.columns[0].cells[start].merge(table.columns[0].cells[end])
            merged_cell.text = group_name

            # Colour diagonal cells green
            col_offset = 1
            for i, column in enumerate(table.columns):
                for j, cell in enumerate(column.cells):
                    if (i + start - 1) == j + col_offset and col_offset < i < len(table.columns) - 1:
                        cell._element.get_or_add_tcPr().append(
                            docx.oxml.parse_xml(
                                f'<w:shd {docx.oxml.ns.nsdecls('w')} w:fill="{REPORT_GREEN}"/>'
                            ))

        # Add gaps between grouping rows
        for group_index, group_name in enumerate(table_subheadings):
            if group_index < len(table_subheadings) - 1:
                subheading_row_height = int(len(table.rows) - 1) / len(table_subheadings)
                start = int(2 + group_index * subheading_row_height)
                end = int(start + subheading_row_height + 1 + group_index)
                blank_row = table.add_row()
                merged_cell = blank_row.cells[0]

                for cell in blank_row.cells[1:]:
                    merged_cell = merged_cell.merge(cell)
                tbl = table._tbl
                new_tr = blank_row._tr
                tbl.remove(new_tr)
                tbl.insert(end + 1, new_tr)

    return document


def style_docx_accuracy(document: Document, table_subheadings: list, scenario: ValidationScenario, moe_threshold=5,
                        accuracy_threshold_yellow=80, accuracy_threshold_green=85) -> Document:
    """
    Sequence through and apply a set of styling and formatting rules for accuracy tables
    """
    for table in document.tables:
        for i, column in enumerate(table.columns):
            header = column.cells[0].text

            # Loop through columns
            for j, cell in enumerate(column.cells):
                val = None
                text = cell.text.strip().replace(',', '')

                # Replace NaN with empty
                if text == 'nan':
                    cell.text = ''

                # Locate first column
                first_column_id = 1
                if scenario == ValidationScenario.EEA38:
                    first_column_id = 0

                # If first column, set numbers to integers and centre-align
                if i <= first_column_id:
                    if j > 0:
                        if cell.text.replace('.', '', 1).isdigit():
                            cell.text = str(int(float(cell.text)))
                        for para in cell.paragraphs:
                            para.alignment = WD_ALIGN_PARAGRAPH.CENTER

                # If not first column:
                else:

                    # Obtain value if cell content is numerical
                    if text.replace('.', '', 1).isdigit():
                        val = float(cell.text)

                        # Convert to 2dp if > 0 or < 100
                        if 0 < val < 100:
                            cell.text = str(round(val, 2))

                    # If a percentage column, format based on set rules
                    if '%' in header and val:

                        # If a margin of error column, colour based on threshold
                        if 'MoE' in header:
                            if val > moe_threshold:
                                rgb_colour = RGBColor(int(REPORT_RED[1:3], 16),
                                                      int(REPORT_RED[3:5], 16),
                                                      int(REPORT_RED[5:7], 16))
                                cell.paragraphs[0].runs[0].font.color.rgb = rgb_colour

                        else:
                            if val > accuracy_threshold_green:
                                cell._element.get_or_add_tcPr().append(
                                    docx.oxml.parse_xml(
                                        f'<w:shd {docx.oxml.ns.nsdecls('w')} w:fill="{REPORT_GREEN}"/>'
                                    ))

                            # If value meets yellow accuracy threshold, fill cell yellow
                            elif val > accuracy_threshold_yellow:
                                cell._element.get_or_add_tcPr().append(
                                    docx.oxml.parse_xml(
                                        f'<w:shd {docx.oxml.ns.nsdecls('w')} w:fill="{REPORT_YELLOW}"/>'
                                    ))
                    # Right align
                    for para in cell.paragraphs:
                        para.alignment = WD_ALIGN_PARAGRAPH.RIGHT

        # If heading row of table, left-align
        for cell in table.rows[0].cells:
            for paragraph in cell.paragraphs:
                paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT

        # Add table subheadings for blind / plausibility
        if scenario == ValidationScenario.EEA38:
            table.add_row()
            subheading_col_width = (len(table.columns) - 1) / len(table_subheadings)
            for k, subheading in enumerate(table_subheadings):
                table.rows[-1].cells[int(1 + (k * subheading_col_width))].text = subheading
                table.rows[-1].cells[int(1 + (k * subheading_col_width))].merge(table.rows[-1].cells[int((k+1) * subheading_col_width)])

            # Move to top of table
            row0 = table.rows[0]
            row1 = table.rows[-1]
            row0._tr.addprevious(row1._tr)

        # Add columns for groupings and merge cells
        else:
            for k, group_name in enumerate(table_subheadings):
                subheading_row_width = int(len(table.rows) - 1) / len(table_subheadings)
                start = int(1 + k * subheading_row_width)
                end = int(start + subheading_row_width - 1)
                merged_cell = table.columns[0].cells[start].merge(table.columns[0].cells[end])
                merged_cell.text = group_name

    return document


def merge_documents(documents_to_merge: list[Document]) -> Document:
    """
    Merge a list of documents into a master document and return
    """
    # If only 1 document to merge, break out of function, returning that document
    if len(documents_to_merge) == 1:
        return documents_to_merge[0]

    # Remove the file suffix that locks down styling and page breaks
    merged_doc = deepcopy(documents_to_merge[0])
    body = merged_doc._body._element
    sectPr = body.xpath('./w:sectPr')[0]
    body.remove(sectPr)

    # For each table to add, add a title & the table
    for index, doc_to_merge in enumerate(documents_to_merge):
        if index > 0:
            for element in doc_to_merge.element.body:
                merged_doc.element.body.append(deepcopy(element))

        # Add a page break if not the last table in document
        if index < len(documents_to_merge) - 1:
            merged_doc.add_page_break()

    # Remove line spacing before first heading
    heading = merged_doc.paragraphs[0]
    heading.paragraph_format.space_before = 0

    # Add back in the suffix that closes the document
    merged_doc._body._element.append(sectPr)

    return merged_doc
