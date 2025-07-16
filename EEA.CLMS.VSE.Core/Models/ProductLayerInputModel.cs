using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the common client-provided attributes required to create a product layer configuration
/// </summary>
[ExcludeFromCodeCoverage]
public class ProductLayerInputModel
{
    [Required(ErrorMessage = "Please enter a product layer name.")]
    public string DisplayName { get; set; } = "";

    public string? AssociatedProductSuite { get; set; } = "";

    public string? AssociatedProduct { get; set; } = "";

    [Required(ErrorMessage = "Please enter a product layer type.")]
    public ProductLayerType? ProductLayerType { get; set; }

    [Required(ErrorMessage = "Please select a boundary.")]
    public int? BoundaryId { get; set; }

    [Required(ErrorMessage = "Please enter the start year.")]
    [ValidYear(ErrorMessage = "Start year must be between 2000 and the current year.")]
    public int? StartYear { get; set; }

    [ValidYear(ErrorMessage = "End year must be between 2000 and the current year.")]
    [ValidEndYear("StartYear", ErrorMessage = "End year must be greater than or equal to the start year.")]
    public int? EndYear { get; set; }

    [Required(ErrorMessage = "Please select an estimator method.")]
    [DisallowStratifiedEstimator()]
    public EstimatorMethod? EstimatorMethod { get; set; }

    [Required(ErrorMessage = "Please enter a version and revision.")]
    public string? ProductLayerVersionAndRevision { get; set; }

    [Required(ErrorMessage = "Please set whether to store the product layer within the internal S3 storage or not.")]
    public bool IsUsingInternalVseService { get; set; } = true;

    [Required(ErrorMessage = "Please select the product layer dataset name.")]
    public string? ProductLayerDatasetPath { get; set; } = "";

    // Additional properties specific to internal S3 storage
    [ConditionalRequired("IsUsingInternalVseService", false, ErrorMessage = "Please enter the external storage URL.")]
    public string? ExternalFileEndpoint { get; set; } = "";

    [ConditionalRequired("IsUsingInternalVseService", false, ErrorMessage = "Please enter the external bucket name.")]
    public string? ExternalBucketName { get; set; } = "";

    [ConditionalRequired("IsUsingInternalVseService", false, ErrorMessage = "Please enter the external access key ID.")]
    public string? ExternalAccessKeyId { get; set; } = "";

    [ConditionalRequired("IsUsingInternalVseService", false, ErrorMessage = "Please enter the external secret.")]
    public string? ExternalSecret { get; set; } = "";

    public bool IsProductLayerDataCompressed { get; set; }
}
