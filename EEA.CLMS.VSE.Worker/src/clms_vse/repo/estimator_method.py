from enum import Enum


class EstimatorMethod(Enum):
    RatioEstimator = 'ratio_estimator_with_indicator_function'
    StratifiedEstimator = 'stratified_estimator'
