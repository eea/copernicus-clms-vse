using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

[ExcludeFromCodeCoverage]
public class ReportStyleDisplay
{
    public int Id { get; set; }
    public string DisplayName { get; set; }
    public int VseFileId { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the report style
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
