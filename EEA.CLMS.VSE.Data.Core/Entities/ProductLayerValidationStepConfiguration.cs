using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ProductLayerValidationStepConfigurationId))]
public class ProductLayerValidationStepConfiguration
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ProductLayerValidationStepConfigurationId { get; set; } = 0; // default to zero for insertion checks

    public string ValidationStep { get; set; } = "";
    public string ValidationStepDescription { get; set; } = "";
    public StepType StepType { get; set; }
    public bool IsEnabled { get; set; }
    public bool FailJobOnError { get; set; }
    public int StepOrder { get; set; }
    public string AutomaticTaskName { get; set; } = "";
    public string AutomaticTaskArguments { get; set; } = "";
    public bool PreventDisable { get; set; }


    // Navigation properties
    public int ProductLayerId { get; set; }
    public ProductLayer ProductLayer { get; set; }
}
