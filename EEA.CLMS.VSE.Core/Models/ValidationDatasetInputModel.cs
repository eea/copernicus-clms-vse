using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to create a validation dataset
/// </summary>
[ExcludeFromCodeCoverage]
public class ValidationDatasetInputModel : ValidationDatasetEditModel
{
    [Required(ErrorMessage = "Please choose a product layer.")]
    public int ProductLayerId { get; set; }
}
