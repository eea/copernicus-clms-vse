using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with boundary datasets
/// </summary>
public interface IBoundaryDatasetService
{
    /// <summary>
    /// Retrieve all boundary datasets for display purposes
    /// </summary>
    /// <returns>A list of all boundary dataset display objects</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<BoundaryDatasetDisplay[]> GetDisplayBoundaryDatasets();

    /// <summary>
    /// Create a new boundary dataset
    /// </summary>
    /// <returns>ID of the created boundary dataset</returns>
    Task<int> CreateNewBoundaryDataset(BoundaryDatasetInputModel boundaryDataset);

    /// <summary>
    /// Deletes a boundary dataset
    /// </summary>
    /// <returns>ID of the deleted boundary dataset</returns>
    Task<int> DeleteBoundaryDataset(int boundaryDatasetId);
}
