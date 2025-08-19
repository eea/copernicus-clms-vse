using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ReportStyleId))]
public class ReportStyle
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ReportStyleId { get; set; }

    public string Name { get; set; }

    public int VseFileId { get; set; }
}
