using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

[ExcludeFromCodeCoverage]
public class BoundaryDatasetDisplay
{
    public int Id { get; set; }
    public string DisplayName { get; set; }
    public int VseFileId { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the boundary dataset
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
