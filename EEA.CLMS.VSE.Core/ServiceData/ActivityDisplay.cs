using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Represents a display version of an Activity with adjusted fields for display purposes.
/// </summary>
[ExcludeFromCodeCoverage]
public class ActivityDisplay
{
    public int Id { get; set; }

    public string DisplayActivityText { get; set; }

    // We need both CreatedAt and DisplayCreatedAt because CreatedAt will be converted to a relative string using a JS interop call
    public DateTime CreatedAt { get; set; }
    public string DisplayCreatedAt { get; set; }
    public (string Url, string Text) DisplayActivityTextWithHyperlink { get; set; }
    public List<ActionType> Actions { get; set; } = new();
}
