using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Validation dataset attributes that are required for display in the ValidationDataset table
/// </summary>
[ExcludeFromCodeCoverage]
public class ValidationDatasetDisplay
{
    public int NumEnabledValidationSteps => NumEnabledAutomaticValidationSteps + NumEnabledManualValidationSteps;

    public int ProductLayerId { get; set; }
    public int ValidationDatasetId { get; set; }
    public string ProductLayerDisplayName { get; set; }
    public ProductLayerType ProductLayerType { get; set; }

    public int NumEnabledAutomaticValidationSteps { get; set; }
    public int NumEnabledManualValidationSteps { get; set; }
    public int NumStartedValidations { get; set; }
    public string LastValidationCompleted { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the product layer
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
