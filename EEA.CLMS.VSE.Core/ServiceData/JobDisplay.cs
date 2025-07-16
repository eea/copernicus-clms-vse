using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Job attributes that are required for display in the Job table
/// </summary>
[ExcludeFromCodeCoverage]
public class JobDisplay
{
    public int Id { get; set; }
    public string JobId { get; set; }
    public string ProductLayerType { get; set; }
    public DateTime StartDate { get; set; }
    public Status Status { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the job
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
