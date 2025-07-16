using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Represents the configuration of a validation step for a product layer
/// </summary>
[ExcludeFromCodeCoverage]
public class ProductLayerValidationStepConfigurationDisplay : IEquatable<ProductLayerValidationStepConfigurationDisplay>
{
    /// <summary>
    /// The unique identifier for the validation step
    /// </summary>
    public int StepId { get; set; }

    /// <summary>
    /// The name of the validation step.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The description of the validation step.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// The type of the validation step.
    /// </summary>
    public StepType Type { get; set; }

    /// <summary>
    /// Indicates whether the validation step is enabled
    /// </summary>
    public bool IsEnabled { get; set; }

    /// <summary>
    /// The sequence of the step to be ran
    /// </summary>
    public int StepOrder { get; set; }

    /// <summary>
    /// Determines whether the step can be disabled or not.
    /// </summary>
    public bool PreventDisable { get; set; }

    /// <summary>
    /// A custom equals override is needed so we can compare the current step configuration with the user edited configuration
    /// </summary>
    /// <param name="other"></param>
    /// <returns></returns>
    public bool Equals(ProductLayerValidationStepConfigurationDisplay other)
    {
        if (other is null)
        {
            return false;
        }

        return StepId == other.StepId && IsEnabled == other.IsEnabled;
    }

    public override bool Equals(object obj)
    {
        return Equals(obj as ProductLayerValidationStepConfigurationDisplay);
    }

    /// <summary>
    /// Combining the StepId and IsEnabled values will give a unique hash code
    /// Needs to be implemented to conform to IEquatable
    /// </summary>
    /// <returns></returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(StepId, IsEnabled);
    }
}
