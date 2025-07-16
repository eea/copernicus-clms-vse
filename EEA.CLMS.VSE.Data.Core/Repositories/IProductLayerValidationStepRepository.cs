using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IProductLayerValidationStepRepository
{
    /// <summary>
    /// Creates a collection of product layer validation steps for a given configuration
    /// </summary>
    /// <param name="productLayerId"></param>
    /// <param name="productLayerSteps"></param>
    /// <returns></returns>
    Task<bool> InsertProductLayerValidationStepsForProductLayer(int productLayerId, ProductLayerStepConfigurationModel.ProductLayerStep[] productLayerSteps);

    /// <summary>
    /// For a given product layer, return all the steps related
    /// </summary>
    /// <param name="productLayerId"></param>
    /// <returns></returns>
    Task<List<ProductLayerValidationStepConfiguration>> GetProductLayerValidationStepConfigurationsByProductLayerId(int productLayerId);

    /// <summary>
    /// For a given set of configuration steps, update them in the repository
    /// </summary>
    /// <param name="productLayerSteps"></param>
    /// <returns></returns>
    Task<bool> UpdateProductLayerValidationStepsForProductLayer(IEnumerable<ProductLayerValidationStepConfiguration> productLayerSteps);
}
