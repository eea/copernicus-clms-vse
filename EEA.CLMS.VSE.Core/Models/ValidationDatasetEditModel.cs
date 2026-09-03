using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to edit a validation dataset
/// </summary>
[ExcludeFromCodeCoverage]
public class ValidationDatasetEditModel
{
    /// <summary>
    /// A MapColumn value is only used for validation datasets associated with a vector product layer
    /// <summary>
    public string? MapColumn { get; set; }
    public string ValueColumn {get; set; }
    public int BlindValidationVseFileId { get; set; }

    public int? PlausibilityValidationVseFileId { get; set; }
    public string Comment { get; set; }
}
