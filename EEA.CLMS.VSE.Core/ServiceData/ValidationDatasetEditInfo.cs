using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Validation dataset attributes that are relevant when editing a Validation Dataset
/// </summary>
[ExcludeFromCodeCoverage]
public class ValidationDatasetEditInfo
{
    public string ProductLayerName { get; set; }
    public ProductLayerType ProductLayerType { get; set; }
    /// <summary>
    /// A MapColumn value is only used for validation datasets associated with a vector product layer
    /// <summary>
    public string? MapColumn { get; set; }
    public string ValueName { get; set; }
    public FileDisplay PlausibilityDataset { get; set; }
    public FileDisplay BlindValidationFile { get; set; }
}
