using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with validation datasets
/// </summary>
public interface IValidationDatasetService
{
    /// <summary>
    /// Gets the algorithm version IDs and names for a validation dataset
    /// </summary>
    /// <returns>A dictionary where the key is the algorithm version ID and the value is the algorithm version name</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<Dictionary<int, string>> GetAllValidationAlgorithmNameAndIds();

    /// <summary>
    /// Gets the version IDs and names for a given product layer
    /// </summary>
    /// <param name="productLayerId">The ID of the available product layer</param>
    /// <param name="throwOnNotFound">Throw an exception if the validation dataset version is not found</param>
    /// <returns>A dictionary where the key is the version ID and the value is the version name</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<Dictionary<int, string>> GetAllValidationDatasetVersionNameAndIds(int productLayerId, bool throwOnNotFound);

    /// <summary>
    /// Gets a page/subset of validation dataset displays
    /// </summary>
    /// <param name="pageNumber">The page to retrieve datasets for</param>
    /// <param name="pageSize">The number of datasets to retrieve</param>
    /// <returns>A PaginatedResult of the validation dataset displays</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<PaginatedResult<ValidationDatasetDisplay>> GetPaginatedDisplayValidationDatasets(int pageNumber, int pageSize);

    /// <summary>
    /// Deletes the given validation dataset.
    /// </summary>
    /// <param name="validationDatasetId">The ID of the validation dataset to delete.</param>
    /// <returns>True if the validation dataset was successfully deleted else False.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when there is an issue accessing the database.
    /// Also thrown when the validation dataset cannot be deleted because it has jobs or steps associated with it.
    /// </exception>
    Task<bool> DeleteValidationDataset(int validationDatasetId);

    /// <summary>
    /// Creates a new validation dataset.
    /// </summary>
    /// <param name="validationInputModel">The input model containing details for the validation dataset.</param>
    /// <returns>The ID of the created validation dataset.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<int> CreateValidationDataset(ValidationDatasetInputModel validationInputModel);

    /// <summary>
    /// Updates an existing validation dataset.
    /// </summary>
    /// <param name="validationDatasetId">The ID of the validation dataset to update.</param>
    /// <param name="editModel">The edit model containing updated details for the validation dataset.</param>
    /// <returns>The ID of the updated validation dataset.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    /// <exception cref="ArgumentException">Thrown when the validation dataset with the specified ID does not exist.</exception>
    Task<int> UpdateValidationDataset(int validationDatasetId, ValidationDatasetEditModel editModel);

    /// <summary>
    /// Gets the product layer name, plausibility dataset, and blind validation file associated with the validation dataset.
    /// </summary>
    /// <param name="validationDatasetId">The ID of the validation dataset.</param>
    /// <returns>
    /// An instance of <see cref="ValidationDatasetEditInfo" /> containing:
    /// - the product layer name (string),
    /// - a <see cref="FileDisplay" /> object for the plausibility dataset,
    /// - and a <see cref="FileDisplay" /> object for the blind validation file.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when the validation dataset is not found.</exception>
    Task<ValidationDatasetEditInfo> GetValidationDatasetEditInfo(int validationDatasetId);
}
