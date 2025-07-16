using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to create a boundary dataset
/// </summary>
[ExcludeFromCodeCoverage]
public class BoundaryDatasetInputModel
{
    [Required(ErrorMessage = "Please enter a boundary dataset name.")]
    public string Name { get; set; } = "";

    public int VseFileId { get; set; }
}
