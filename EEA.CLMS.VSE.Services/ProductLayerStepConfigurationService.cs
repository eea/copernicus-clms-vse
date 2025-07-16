using System.Text.Json;
using System.Text.Json.Serialization;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.Services;

namespace EEA.CLMS.VSE.Services;

public class ProductLayerStepConfigurationService : IProductLayerStepConfigurationService
{
    private readonly string _productLayerConfigurationFilePath;

    public ProductLayerStepConfigurationService(ProductLayerConfigurationParameters productLayerConfigurationFilePath)
    {
        _productLayerConfigurationFilePath = productLayerConfigurationFilePath.FilePath;
    }

    /// <summary>
    /// Read the configuration from JSON and return the appropriate steps
    /// </summary>
    /// <param name="productLayerType"></param>
    /// <returns></returns>
    public async Task<ProductLayerStepConfigurationModel> GetProductLayerStepConfigurationByProductLayerType(ProductLayerType productLayerType)
    {
        string fileName = _productLayerConfigurationFilePath;
        string productLayerStepData = await File.ReadAllTextAsync(fileName);

        var serializeOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            }
        };

        var configurations = JsonSerializer.Deserialize<ProductLayerStepConfigurationModel[]>(productLayerStepData, serializeOptions)!;

        var configuration = configurations.FirstOrDefault(a => a.ProductLayerType == productLayerType);

        // ensure the config isn't null, and there are no dupe step orders
        if (configuration == null)
        {
            throw new ProductLayerConfigurationMissing(productLayerType);
        }

        // ensure the config has no no dupe step orders
        if (configuration.ProductLayerSteps.Select(s => s.Order).Distinct().Count() != configuration.ProductLayerSteps.Count)
        {
            throw new ProductLayerConfigurationInvalidException(productLayerType);
        }

        return configuration;
    }
}
