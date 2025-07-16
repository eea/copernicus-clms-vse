using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Product layer attributes that are required for display in the ProductLayer table
/// </summary>
[ExcludeFromCodeCoverage]
public class ProductLayerDisplay
{
    public int Id { get; set; }
    public string DisplayName { get; set; }
    public ProductLayerType ProductLayerType { get; set; }
    public int NumEnabledAutomaticValidationSteps { get; set; }
    public int NumEnabledManualValidationSteps { get; set; }
    public bool IsUsingInternalVseService { get; set; }
    public EstimatorMethod EstimatorMethod { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the product layer
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
