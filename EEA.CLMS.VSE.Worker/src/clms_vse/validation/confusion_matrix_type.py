from enum import Enum


class ConfusionMatrixType(Enum):
    Accuracy = 'accuracy'
    Count = 'count'
    Weighted = 'weighted'
    GRAMDCount = 'gramd_count'
    GRAMDAgreement = 'gramd_agreement'
