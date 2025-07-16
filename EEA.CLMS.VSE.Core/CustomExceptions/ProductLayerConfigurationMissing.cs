using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.CustomExceptions;

[ExcludeFromCodeCoverage]
public class ProductLayerConfigurationMissing(ProductLayerType productLayerType) : ArgumentException
{
    public ProductLayerType ProductLayerType { get; set; } = productLayerType;
}
