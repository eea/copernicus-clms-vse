using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Validation dataset attributes that are relevant when editing a job
/// </summary>
[ExcludeFromCodeCoverage]
public class JobStepDisplay
{
    public int ValidationDatasetId { get; set; }
    public int ValidationStepId { get; set; }
    public string Step { get; set; }
    public StepType Type { get; set; }
    public Status Status { get; set; }
    public String ErrorMessage { get; set; }

    /// <summary>
    /// Only for use with manual steps. Handles the state of the "Step complete" checkbox.
    /// </summary>
    public bool? StepComplete { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the step
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
