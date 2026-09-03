using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationDatasetVersionId))]
public class ValidationDatasetVersion
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ValidationDatasetVersionId { get; set; }
    public int ValidationDatasetId { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? PlausibilityValidationFileId { get; set; }
    public int BlindValidationFileId { get; set; }
    public string Version { get; set; }

    /// <summary>
    /// For vector products, specifies which column to extract from
    /// </summary>
    public string? MapColumn { get; set; }

    /// <summary>
    /// Specifies which column to use from the validation dataset for the analysis (e.g. confusion matrix or scatter plots)
    /// </summary>
    public string ValueColumn { get; set; }

    // Navigation properties
    public ValidationDataset ValidationDataset { get; set; }
    public VSEFile? PlausibilityValidationFile { get; set; }
    public VSEFile BlindValidationFile { get; set; }
    public ICollection<ValidationJob> ValidationJobs { get; set; } = new List<ValidationJob>();
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
