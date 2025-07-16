using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationStepId), nameof(VseFileId))]
public class ValidationStepFile
{
    public int ValidationStepId { get; set; }
    public int VseFileId { get; set; }

    // Navigation properties
    public ValidationStep ValidationStep { get; set; }
    public VSEFile File { get; set; }
}
