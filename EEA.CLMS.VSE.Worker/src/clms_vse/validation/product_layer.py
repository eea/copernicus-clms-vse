from enum import Enum


class ProductLayer(Enum):
    """
    Enum of product layer
    NOTE: this is the list currently hardcoded in the UI
    """
    BuildingBlockHeightModel = 'Building Block Height Model (BBHM)'
    ClcStatus = 'CLC Status'
    ClcBbRaster = 'CLCplus BB Raster'
    ClcChange = 'CLC Change'
    CoastalZonesChange = 'Coastal Zones Change'
    CoastalZonesStatus = 'Coastal Zones Status'
    CoverCrops = 'Cover Crops (CC)'
    CropDiversityAndDiversification = 'Crop Diversity and Diversification (CDD)'
    CropTypes = 'Crop Types (CT)'
    DominantLeafType = 'Dominant Leaf Type (DLT)'
    DominantLeafTypeChange = 'Dominant Leaf Type Change (DLTC)'
    EuHydroClmsReference = 'EU Hydro CLMS reference'
    EuHydroWaterManagement = 'EU Hydro water management'
    FallowLand = 'Fallow Land (FL)'
    ForestType = 'Forest Type (FTY)'
    Grassland = 'Grassland (GRA)'
    GrasslandChange = 'Grassland Change (GRAC)'
    GrasslandMowingDates = 'Grassland Mowing Dates (GRAMD)'
    GrasslandMowingEvents = 'Grassland Mowing Events (GRAME)'
    HarvestAndBareSoil = 'Harvest and Bare Soil (HBS)'
    HerbaceousCover = 'Herbaceous Cover (HER)'
    ImperviousBuiltUp = 'Impervious Built-Up (IBU)'
    ImperviousBuiltUpChange = 'Impervious Built-Up Change (IBUC)'
    ImperviousnessChange = 'Imperviousness Change (IMDC)'
    ImperviousnessChangeClassified = 'Imperviousness Change Classified (IMCC)'
    ImperviousnessDensity = 'Imperviousness Density (IMD)'
    LandUseChangeAndForestry = 'Land Use, Land Use Change and Forestry (LULUCF)'
    N2kChange = 'N2K Change'
    N2kStatus = 'N2K Status'
    PbsrChange = 'PBSR Change'
    PermanentBareSoilAndRock = 'Permanent Bare Soil and Rock (PBSR)'
    ProtectedAreas = 'Protected Areas (PA)'
    RiparianZonesChange = 'Riparian Zones Change'
    RiparianZonesStatus = 'Riparian Zones Status'
    SmallLandscapeFeatures = 'Small Landscape Features (SLF)'
    SmallWoodyFeatures = 'Small Woody Features (SWF)'
    SwfSlfChange = 'SWF/SLF Change'
    TreeCoverChangeMask = 'Tree Cover Change Mask (TCCM)'
    TreeCoverDensity = 'Tree Cover Density (TCD)'
    UrbanAtlasChange = 'Urban Atlas Change'
    UrbanAtlasLandUseLandCover = 'Urban Atlas Land Cover/Land Use'
    WoodyVegetationLayer = 'Woody Vegetation Layer (WVL)'


# Define values to be excluded from analysis per product layer
# NOTE: only defined for currently validated product layers
PRODUCT_LAYER_EXCLUDED_VALUES = {
    ProductLayer.ClcBbRaster: [254, 255],
    ProductLayer.CropTypes: [65535],
    ProductLayer.ForestType: [254, 255],
    ProductLayer.Grassland: [255],
    ProductLayer.GrasslandChange: [255],
    ProductLayer.GrasslandMowingDates: [65535],
    ProductLayer.GrasslandMowingEvents: [255],
    ProductLayer.HerbaceousCover: [255],
    ProductLayer.ImperviousBuiltUp: [255],
    ProductLayer.ImperviousBuiltUpChange: [255],
    ProductLayer.ImperviousnessDensity: [255],
    ProductLayer.ImperviousnessChangeClassified: [255],
    ProductLayer.LandUseChangeAndForestry: [254, 255],
    ProductLayer.ProtectedAreas: [],
    ProductLayer.SmallWoodyFeatures: [],
    ProductLayer.TreeCoverDensity: [255],
    ProductLayer.UrbanAtlasLandUseLandCover: [],
    ProductLayer.WoodyVegetationLayer: [254, 255]
}
