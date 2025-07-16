using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IProductLayerRepository
{
    /// <summary>
    /// Creates a new product layer in the repository.
    /// </summary>
    /// <param name="productLayer">The product layer to create.</param>
    /// <returns>The created product layer entity.</returns>
    Task<ProductLayer> Create(ProductLayer productLayer);

    /// <summary>
    /// Deletes a product layer by its ID.
    /// </summary>
    /// <param name="id">The ID of the product layer to delete.</param>
    /// <returns>True if the product layer was successfully deleted else false.</returns>
    Task<bool> DeleteById(int id);

    /// <summary>
    /// Gets a product layer by its ID.
    /// </summary>
    /// <param name="id">The ID of the product layer to retrieve.</param>
    /// <param name="throwOnNotFound">If true, throws an exception if the product layer is not found.</param>
    /// <returns>The product layer entity if found else null.</returns>
    Task<ProductLayer?> GetById(int id, bool throwOnNotFound);

    /// <summary>
    /// Updates the name of an existing product layer.
    /// </summary>
    /// <param name="productLayerId">The ID of the product layer to update.</param>
    /// <param name="newName">The new name for the product layer.</param>
    /// <returns>The updated product layer.</returns>
    /// <exception cref="EntityNotFoundException">Thrown when the product layer is not found.</exception>
    Task<ProductLayer> UpdateProductLayerName(int productLayerId, string newName);

    /// <summary>
    /// Gets a paged result of product layers based on the supplied index
    /// </summary>
    /// <returns>A list of product layers.</returns>
    Task<List<ProductLayer>> GetPageOfProductLayers(int pageIndex, int pageSize);

    /// <summary>
    /// Returns a total count of all items which exist in the repository
    /// </summary>
    Task<int> GetCountOfAllProductLayers();
}
