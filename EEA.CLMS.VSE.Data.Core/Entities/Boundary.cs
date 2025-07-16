using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(BoundaryId))]
public class Boundary
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int BoundaryId { get; set; }

    public string Name { get; set; }

    public int VseFileId { get; set; }

    // Navigation properties
    public List<ProductLayer>? ProductLayers { get; set; }
}
