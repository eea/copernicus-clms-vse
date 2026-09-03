from enum import Enum


class ProductLayerType(Enum):
    CategoricalRaster = 'categorical_raster'
    CategoricalVector = 'categorical_vector'
    ContinuousRaster = 'continuous_raster'
    ContinuousVector = 'continuous_vector'
    GRAMD = 'gramd'
