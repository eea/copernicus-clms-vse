using System.Text.Json;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ProductLayerValidationStepRepository : IProductLayerValidationStepRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ProductLayerValidationStepRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    /// <summary>
    /// Inserts a number of steps into the database.
    /// </summary>
    /// <param name="productLayerId"></param>
    /// <param name="productLayerSteps"></param>
    /// <returns></returns>
    public async Task<bool> InsertProductLayerValidationStepsForProductLayer(int productLayerId, ProductLayerStepConfigurationModel.ProductLayerStep[] productLayerSteps)
    {

        foreach (var productLayerStep in productLayerSteps)
        {
            var productLayerValidationStepConfiguration = new ProductLayerValidationStepConfiguration
            {
                AutomaticTaskName = productLayerStep.AutomaticTaskName,
                ProductLayerId = productLayerId,
                AutomaticTaskArguments = JsonSerializer.Serialize(productLayerStep.AutomaticTaskArguments),
                StepType = productLayerStep.StepType,
                IsEnabled = true,
                StepOrder = productLayerStep.Order,
                ValidationStepDescription = productLayerStep.Description,
                ValidationStep = productLayerStep.DisplayName,
                FailJobOnError = productLayerStep.FailEntireJobOnStepFailure,
                PreventDisable = productLayerStep.PreventDisable,
            };

            _applicationDbContext.ProductLayerValidationStepConfigurations.Add(productLayerValidationStepConfiguration);
        }
        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Updates a number of steps into the database.
    /// </summary>
    /// <param name="productLayerSteps"></param>
    /// <returns></returns>
    public async Task<bool> UpdateProductLayerValidationStepsForProductLayer(IEnumerable<ProductLayerValidationStepConfiguration> productLayerSteps)
    {
        foreach (var productLayerStep in productLayerSteps)
        {
            _applicationDbContext.ProductLayerValidationStepConfigurations.Update(productLayerStep);
        }
        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public Task<List<ProductLayerValidationStepConfiguration>> GetProductLayerValidationStepConfigurationsByProductLayerId(int productLayerId)
    {
        return _applicationDbContext
            .ProductLayerValidationStepConfigurations
            .Where(s => s.ProductLayerId == productLayerId)
            .ToListAsync();
    }
}
