using EEA.CLMS.VSE.Core.Models;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Validation dataset attributes that are relevant when editing a job
/// </summary>
[ExcludeFromCodeCoverage]
public class JobEditInfo
{
    public string ProductLayerTypeDisplayName;

    public string ProductLayerDisplayName { get; set; }

    public string ValidationAlgorithmDisplayName { get; set; }

    public Status JobStatus { get; set; }

    public FileDisplay? QcToolOutputJson { get; set; }
    public FileDisplay? UsabilityReport { get; set; }
    public List<FileDisplay>? SupportingDocumentation { get; set; }
    public FileDisplay? ValidationReport { get; set; }

    public List<decimal>? BinBoundaries { get; set; }
    public List<AggregatedCategoryInputModel>? AggregatedCategories { get; set; }

    /// <summary>
    /// Determines whether the first bin boundary should be treated as its own bin
    /// e.g. "0" or merged into the first range e.g. ">0–10".
    /// </summary>
    public bool IsFirstBinSeparate { get; set; } = true;
}
