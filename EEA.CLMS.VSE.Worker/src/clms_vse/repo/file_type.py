from enum import Enum


class FileType(Enum):
    Boundary = 'boundary'
    BlindValidation = 'blind_validation'
    ExtractedBlindValidation = 'extracted_blind_validation'
    ExtractedPlausibilityValidation = 'extracted_plausibility_validation'
    PlausibilityValidation = 'plausibility_validation'
    OutputCsv = 'output_csv'
    OutputDocx = 'output_docx'
    OutputPng = 'output_png'
    QCToolOutput = 'qc_tool_output'


VALIDATION_FILE_MAPPING = {
    FileType.BlindValidation: FileType.ExtractedBlindValidation,
    FileType.PlausibilityValidation: FileType.ExtractedPlausibilityValidation
}

VALIDATION_TYPE_MAPPING = {
    FileType.BlindValidation: 'Blind',
    FileType.ExtractedBlindValidation: 'Blind',
    FileType.PlausibilityValidation: 'Plausibility',
    FileType.ExtractedPlausibilityValidation: 'Plausibility'
}
