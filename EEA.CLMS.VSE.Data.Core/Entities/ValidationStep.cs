using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ValidationStepId))]
public class ValidationStep
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ValidationStepId { get; set; }

    public int ValidationJobId { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public bool IsManual { get; set; }
    public Status Status { get; set; }
    public int StepOrder { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public bool FailJobOnError { get; set; }
    public string? AutomaticTaskName { get; set; }
    public string? AutomaticTaskArguments { get; set; }

    // Navigation properties
    public ValidationJob ValidationJob { get; set; }
    public ICollection<ValidationStepFile> ValidationStepFiles { get; set; }
    public ICollection<Activity> Activities { get; set; }
}
