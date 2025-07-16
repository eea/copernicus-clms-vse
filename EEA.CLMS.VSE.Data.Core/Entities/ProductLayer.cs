using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Core.Entities;

[ExcludeFromCodeCoverage]
[PrimaryKey(nameof(ProductLayerId))]
public class ProductLayer
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ProductLayerId { get; set; }

    public string AssociatedProductSuite { get; set; }
    public string AssociatedProduct { get; set; }

    public ProductLayerType ProductLayerType { get; set; }

    public string ProductLayerName { get; set; }

    /// <summary>
    /// The method used to get the measure of statistical variance in the accuracy results among other things
    /// </summary>
    public EstimatorMethod EstimatorMethod { get; set; }

    /// <summary>
    /// The range of years the product layer covers e.g. "2018 to 2022"
    /// </summary>
    public string Years { get; set; }

    /// <summary>
    /// Whether the ProductLayer uses an internal S3 service to store datasets over an external service
    /// </summary>
    public bool IsUsingInternalVseService { get; set; }

    /// <summary>
    /// The product layer dataset container path stored on an internal S3 service
    /// </summary>
    public string? ProductLayerDatasetPath { get; set; }
    public string? ExternalFileEndpoint { get; set; }
    public string? ExternalBucketName { get; set; }
    public string? ExternalAccessKeyId { get; set; }
    public string? ExternalSecret { get; set; }
    public int BoundaryId { get; set; }
    public bool IsProductLayerDataCompressed { get; set; }
    /// <summary>
    /// e.g. v01_r03
    /// </summary>
    public string ProductLayerVersionAndRevision { get; set; }

    // Navigation properties
    public ICollection<ProductLayerValidationStepConfiguration> ProductLayerValidationStepConfigurations { get; set; } = new List<ProductLayerValidationStepConfiguration>();
    public Boundary Boundary { get; set; }
    public ValidationDataset? ValidationDataset { get; set; }


    [NotMapped]
    public string FormattedProductLayerName { get { return $"{ProductLayerName} ({Years}) {ProductLayerVersionAndRevision}"; } }
}
