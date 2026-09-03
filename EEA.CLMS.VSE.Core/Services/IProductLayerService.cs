using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with product layers
/// </summary>
public interface IProductLayerService
{
    /// <summary>
    /// Gets the IDs and names of all product layers.
    /// </summary>
    /// <returns>A dictionary where the key is the product layer ID and the value is the product layer name.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<Dictionary<int, string>> GetAllProductLayerNameAndIds();

    /// <summary>
    /// Gets the IDs and names of all product layers.
    /// </summary>
    /// <returns>A dictionary where the key is the product layer ID and the value is the product layer name.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<Dictionary<int, string>> GetProductLayerNameAndIdsNotAttachedToDataset();

    /// <summary>
    /// Gets a page/subset of product layer displays.
    /// </summary>
    /// <param name="pageNumber"></param>
    /// <param name="pageSize"></param>
    /// <returns>A PaginatedResult of the product layer displays</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<PaginatedResult<ProductLayerDisplay>> GetPaginatedDisplayProductLayers(int pageNumber, int pageSize);

    /// <summary>
    /// Retrieves the product layer configuration for the specified Product layer ID.
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<ProductLayerDisplay> GetProductLayerById(int id);

    /// <summary>
    /// Gets the product layer type for the specified product layer ID.
    /// </summary>
    /// <param name="productLayerId">The product layer ID.</param>
    /// <returns>The product layer type.</returns>
    Task<ProductLayerType> GetProductLayerType(int productLayerId);

    /// <summary>
    /// Retrieve the paths of all available product layer datasets stored internally.
    /// </summary>
    Task<string[]> GetAvailableInternalDatasets();

    /// <summary>
    /// Retrieve the paths of all available product layer datasets stored on an external S3.
    /// </summary>
    /// <param name="s3ConnectionDetails"></param>
    /// <returns></returns>
    Task<string[]> GetAvailableExternalDatasets(S3ConnectionDetails s3ConnectionDetails);

    /// <summary>
    /// Retrieves all step configurations for the given product layer ID
    /// </summary>
    /// <param name="productLayerId"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<ProductLayerValidationStepConfigurationDisplay[]> GetStepConfigurationsForProductLayer(int productLayerId);

    /// <summary>
    /// Creates a new product layer configuration using the provided product layer input model.
    /// </summary>
    /// <param name="productLayerInputModel">The product layer input model containing the details of the product layer to be created.</param>
    /// <returns> The ID of the created product layer. </returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue creating the product layer configuration.</exception>
    Task<int> CreateNewProductLayerConfiguration(ProductLayerInputModel productLayerInputModel);

    /// <summary>
    /// Updates a product layer configuration.
    /// </summary>
    /// <param name="productLayerId"></param>
    /// <param name="productLayerName"></param>
    /// <param name="stepConfigurations">The step configurations to apply to the product layer</param>
    /// <returns>ID of the updated product layer</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<int> UpdateProductLayerConfiguration(int productLayerId, string productLayerName, ProductLayerValidationStepConfigurationDisplay[] stepConfigurations);

    /// <summary>
    /// Deletes a product layer configuration.
    /// </summary>
    /// <param name="productLayerId">The ID of the product layer to be deleted.</param>
    /// <returns>A boolean indicating whether the deletion was successful.</returns>
    /// <exception cref="ArgumentException">Thrown when the provided product layer ID is invalid.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the product layer configuration cannot be deleted.</exception>
    Task<bool> DeleteProductLayerConfiguration(int productLayerId);
}
