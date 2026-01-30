using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to create a job
/// </summary>
[ExcludeFromCodeCoverage]
public class JobInputModel
{
    [Required(ErrorMessage = "Please enter a product layer.")]
    public int ProductLayerId { get; set; }

    [Required(ErrorMessage = "Please enter a validation dataset version.")]
    public int ValidationDatasetVersionId { get; set; }

    [Required(ErrorMessage = "Please enter a validation dataset algorithm version.")]
    public int ValidationDatasetAlgorithmId { get; set; }

    public int? QcToolOutputFileId { get; set; }

    public List<int>? SupportingDocumentationFileIds { get; set; }

    public bool IsBinInputRequired { get; set; } = false;

    public List<decimal> BinBoundaries { get; set; } = new();

    public bool IsAggregatedCategoryInputRequired { get; set; }

    public List<AggregatedCategoryInputModel> AggregatedCategories { get; set; } = new();

    /// <summary>
    /// Determines whether the first bin boundary should be treated as its own bin
    /// e.g. "0" or merged into the first range e.g. ">0–10".
    /// </summary>
    public bool IsFirstBinSeparate { get; set; } = true;
}
