using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to edit a product layer configuration
/// </summary>
[ExcludeFromCodeCoverage]
public class ProductLayerEditModel
{
    // Property for displaying ProductLayerType
    public string ProductLayerTypeDisplay => ProductLayerType.GetDescription();

    // Property for displaying IsUsingInternalVseService
    public string S3ServiceDisplay => IsUsingInternalVseService ? "Internal S3 Bucket" : "External S3 Bucket";
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a product layer name.")]
    public string DisplayName { get; set; } = "";

    [Required]
    public ProductLayerType ProductLayerType { get; set; }

    [Required]
    public EstimatorMethod EstimatorMethod { get; set; }

    [Required]
    public bool IsUsingInternalVseService { get; set; } = true;

    [Required]
    public ProductLayerValidationStepConfigurationDisplay[] ValidationStepConfigurations { get; set; }
}
