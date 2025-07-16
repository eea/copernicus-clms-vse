using EEA.CLMS.VSE.Core.Models;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract for determining the steps required for each product layer
/// </summary>
public interface IProductLayerStepConfigurationService
{
    /// <summary>
    /// For a given product layer type, return all of the available steps
    /// </summary>
    /// <param name="productLayerType"></param>
    /// <returns></returns>
    Task<ProductLayerStepConfigurationModel> GetProductLayerStepConfigurationByProductLayerType(ProductLayerType productLayerType);
}
