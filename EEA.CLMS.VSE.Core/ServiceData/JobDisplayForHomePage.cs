using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Job attributes that are required for display in the Job table
/// </summary>
[ExcludeFromCodeCoverage]
public class JobDisplayForHomePage
{
    public (string url, string text) Job { get; set; }
    public Status Status { get; set; }
}
