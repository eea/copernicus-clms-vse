using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to create a report style document
/// </summary>
[ExcludeFromCodeCoverage]
public class ReportStyleInputModel
{
    [Required(ErrorMessage = "Please enter a report style name.")]
    public string Name { get; set; } = "";

    public int VseFileId { get; set; }
}
