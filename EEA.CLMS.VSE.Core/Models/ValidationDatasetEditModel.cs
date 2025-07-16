using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to edit a validation dataset
/// </summary>
[ExcludeFromCodeCoverage]
public class ValidationDatasetEditModel
{
    public string ValueColumn {get; set; }
    public int BlindValidationVseFileId { get; set; }

    public int? PlausibilityValidationVseFileId { get; set; }
    public string Comment { get; set; }
}
