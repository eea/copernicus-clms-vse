using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.CustomExceptions;

[ExcludeFromCodeCoverage]
public class ProductLayerConfigurationInvalidException(ProductLayerType productLayerType) : ArgumentException
{
    public ProductLayerType ProductLayerType { get; set; } = productLayerType;
}
