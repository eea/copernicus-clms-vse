using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories
{
    public interface IValidationDatasetRepository
    {
        /// <summary>
        /// Creates a new validation dataset in the repository.
        /// </summary>
        /// <param name="validationDataset">The validation dataset to create.</param>
        /// <returns>The ID of the created validation dataset.</returns>
        Task<int> Create(ValidationDataset validationDataset);
                
        /// <summary>
        /// Deletes a validation dataset by its ID.
        /// </summary>
        /// <param name="id">The ID of the validation dataset to delete.</param>
        /// <returns>True if the validation dataset was successfully deleted else false.</returns>
        Task<bool> DeleteById(int id);

        /// <summary>
        /// Creates a new validation dataset version
        /// </summary>
        /// <param name="validationDatasetVersion">The entity to be created.</param>
        /// <returns>Returns the created validation dataset version.</returns>
        Task<ValidationDatasetVersion> CreateValidationDatasetVersion(ValidationDatasetVersion validationDatasetVersion);

        /// <summary>
        /// Gets a validation dataset by its ID.
        /// </summary>
        /// <param name="id">The ID of the validation dataset to retrieve.</param>
        /// <param name="throwOnNotFound">If true, throws an exception if the validation dataset is not found.</param>
        /// <returns>The validation dataset entity if found else null.</returns>
        Task<ValidationDataset?> GetById(int id, bool throwOnNotFound);

        /// <summary>
        /// Gets a validation dataset by its ID.
        /// </summary>
        /// <param name="id">The ID of the validation dataset to retrieve.</param>
        /// <param name="throwOnNotFound">If true, throws an exception if the validation dataset is not found.</param>
        /// <returns>The validation dataset entity if found else null.</returns>
        Task<ValidationDataset?> GetByProductLayerId(int productLayerId, bool throwOnNotFound);


        /// <summary>
        /// Gets a paged result of product layers based on the supplied index
        /// </summary>
        /// <returns>A list of product layers.</returns>
        Task<List<ValidationDataset>> GetPageOfValidationDatasets(int pageIndex, int pageSize);

        /// <summary>
        /// Returns a total count of all items which exist in the repository
        /// </summary>
        Task<int> GetCountOfAllValidationDatasets();
    }
}
