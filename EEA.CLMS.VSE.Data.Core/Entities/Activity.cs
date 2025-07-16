using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

/// <summary>
/// An Activity is essentially a comment with a specified 'activity type' and metadata
/// </summary>
[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ActivityId))]
public class Activity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ActivityId { get; set; }
    public string? UserId { get; set; }
    public ActivityType ActivityType { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Comment { get; set; }

    public int? ProductLayerId { get; set; }
    public int? ProductLayerValidationStepConfigurationId { get; set; }
    public int? ValidationDatasetId { get; set; }
    public int? ValidationDatasetVersionId { get; set; }
    public int? ValidationJobId { get; set; }
    public int? ValidationStepId { get; set; }
    public int? VseFileId { get; set; }

    //Navigation Properties
    public ProductLayer? ProductLayer { get; set; }
    public ProductLayerValidationStepConfiguration? ProductLayerValidationStepConfiguration { get; set; }
    public ValidationDataset? ValidationDataset { get; set; }
    public ValidationDatasetVersion? ValidationDatasetVersion { get; set; }
    public ValidationJob? ValidationJob { get; set; }
    public ValidationStep? ValidationStep { get; set; }
    public VSEFile? VseFile { get; set; }
}
