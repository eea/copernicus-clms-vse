using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationDatasetId))]
public class ValidationDataset
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ValidationDatasetId { get; set; }
    public int ProductLayerId { get; set; }
    /// <summary>
    /// Specifies which column to use from the validation dataset for the analysis (e.g. confusion matrix or scatter plots)
    /// </summary>
    // Navigation properties
    public ProductLayer ProductLayer { get; set; }
    public ICollection<ValidationDatasetVersion> ValidationDatasetVersions { get; set; } = new List<ValidationDatasetVersion>();
    public ICollection<ValidationJob> ValidationJobs { get; set; }
}
