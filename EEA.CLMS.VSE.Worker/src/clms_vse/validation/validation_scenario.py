from enum import Enum
from typing import NamedTuple


class ValidationScenario(Enum):
    EEA38 = 'EEA38'  # Whole dataset
    BGR = 'BGR'  # Biogeographical region
    VA = 'VA'  # Validation area


class ValidationScenarioParameters(NamedTuple):
    group_column: str | None
    weight_column: str


# NOTE: Weight EEA38 is to be used for both BGR and EEA38 scenarios
SCENARIO_PARAMETERS_MAPPING = {
    ValidationScenario.EEA38: ValidationScenarioParameters(group_column=None, weight_column='Weight_EEA38'),
    ValidationScenario.BGR: ValidationScenarioParameters(group_column='Strata_BGR', weight_column='Weight_EEA38'),
    ValidationScenario.VA: ValidationScenarioParameters(group_column='VA_ID', weight_column='Weight_VA')
}
