using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationJobId))]
public class ValidationJob
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ValidationJobId { get; set; }

    public int ProductLayerId { get; set; }
    public int ValidationDatasetId { get; set; }
    public int ValidationDatasetVersionId { get; set; }
    public int ValidationModuleId { get; set; }
    public Status JobStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CreatedBy { get; set; }
    public decimal[]? BinBoundaries { get; set; } = null;
    public bool IsFirstBinSeparate { get; set; }

    public string? AggregatedCategories { get; set; }

    // Navigation properties
    public ProductLayer ProductLayer { get; set; }
    public ValidationDataset ValidationDataset { get; set; }
    public ValidationModule ValidationModule { get; set; }
    public ValidationDatasetVersion ValidationDatasetVersion { get; set; }
    public ICollection<ValidationJobFile> ValidationJobFiles { get; set; }

}
