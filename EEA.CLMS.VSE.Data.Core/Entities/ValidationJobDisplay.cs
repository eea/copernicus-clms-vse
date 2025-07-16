using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationJobId))]
public class ValidationJobDisplay
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ValidationJobId { get; set; }

    public string FormattedProductLayerName { get; set; }

    public DateTime CreatedAt { get; set; }

    public Status JobStatus { get; set; }
}
