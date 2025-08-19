from copy import deepcopy
import os
from pathlib import Path

from cloudpathlib import CloudPath
import docx
from docx import Document
from docx.shared import RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
import pandas as pd
import pypandoc

from clms_vse.validation.confusion_matrix_type import ConfusionMatrixType
from clms_vse.validation.validation_scenario import ValidationScenario


def create_figure_document(report_tables: dict, scenario: ValidationScenario, validation_type: str,
                           confusion_matrix_type: ConfusionMatrixType, report_style_template: CloudPath,
                           tmp_dir: str) -> Document:
    """
    Compiles data tables into docx format and exports to file
    """
    if confusion_matrix_type == ConfusionMatrixType.Accuracy:
        table_title = f'{confusion_matrix_type.value.capitalize()} - {scenario.value} ({validation_type})'

        # Reset dataframe index for each report table
        for key, table_df in report_tables.items():
            format_dataframe_for_docx(table_df)

        # If EEA38 scenario, combine blind + plausibility tables
        if scenario == ValidationScenario.EEA38:
            table_subheadings = list(report_tables)
            concat_df = extend_blind_plausibility_dfs(report_tables)

        # If BGR / VA scenario, combine groups vertically
        else:
            table_title = f'{confusion_matrix_type.value.capitalize()} - {scenario.value} ({validation_type})'
            table_subheadings = list(report_tables)
            concat_df = append_scenario_group_dfs(report_tables, scenario)

        docx_path = os.path.join(tmp_dir, 'document.docx')
        data_docx = convert_dataframe_to_docx(concat_df, table_title, docx_path, tmp_dir, report_style_template)
        data_docx = style_docx_accuracy(data_docx, table_subheadings, scenario)

        return data_docx


def format_dataframe_for_docx(data_df: pd.DataFrame) -> pd.DataFrame:
    """
    Formats dataframe for docx by renaming columns and converting decimals to percentages
    """
    data_df.index.name = 'Map'
    data_df.reset_index(inplace=True)

    data_df.rename(columns={
        'Map': 'Product Class',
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
        if '%' in col:
            data_df[col] = data_df[col] * 100
            data_df[col] = round(data_df[col], 1)

    return data_df


def extend_blind_plausibility_dfs(report_tables: dict) -> pd.DataFrame:
    """
    Creates one table from both blind + plausibility tables, extending onto the end as new columns
    """
    dataframes = []
    for i, (key, df) in enumerate(report_tables.items()):
        if i == 0:
            dataframes.append(df)
        else:
            dataframes.append(df.iloc[:, 1:])

    concatenated_df = pd.concat(dataframes, axis=1)
    return concatenated_df


def append_scenario_group_dfs(report_tables: dict, scenario: ValidationScenario) -> pd.DataFrame:
    """
    Creates an extended table from all group scenarios, appending onto the end as new rows
    """
    dataframes = []

    # For each scenario grouping, insert the scenario + group name into new colum
    for i, (key, df) in enumerate(report_tables.items()):
        df.insert(0, scenario.value, key)
        dataframes.append(df)

    # Concatenate all dataframes
    concatenated_df = pd.concat(dataframes, axis=0)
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


def style_docx_accuracy(document: Document, table_subheadings: list[str], scenario: ValidationScenario, moe_threshold=5,
                        accuracy_threshold_yellow=80, accuracy_threshold_green=85) -> Document:
    """
    Sequence through and apply a set of styling and formatting rules for document table
    """
    # Style the table further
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
                                cell.paragraphs[0].runs[0].font.color.rgb = RGBColor(255, 0, 0)

                        else:
                            # If value meets green accuracy threshold, fill cell green
                            if val > accuracy_threshold_green:
                                cell._element.get_or_add_tcPr().append(
                                    docx.oxml.parse_xml(
                                        r'<w:shd {} w:fill="C6EFCE"/>'.format(docx.oxml.ns.nsdecls('w'))))

                            # If value meets yellow accuracy threshold, fill cell yellow
                            elif val > accuracy_threshold_yellow:
                                cell._element.get_or_add_tcPr().append(
                                    docx.oxml.parse_xml(
                                        r'<w:shd {} w:fill="FFEB9C"/>'.format(docx.oxml.ns.nsdecls('w'))))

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
