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
}
