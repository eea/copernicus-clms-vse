using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationJobId), nameof(VseFileId))]
public class ValidationJobFile
{
    public int ValidationJobId { get; set; }
    public int VseFileId { get; set; }

    // Navigation properties
    public ValidationJob ValidationJob { get; set; }
    public VSEFile File { get; set; }
}
