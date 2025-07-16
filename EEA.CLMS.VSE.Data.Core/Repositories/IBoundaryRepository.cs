using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IBoundaryRepository
{
    /// <summary>
    /// Creates and returns a Boundary from the datastore
    /// </summary>
    /// <returns></returns>
    Task<Boundary> Create(Boundary file);

    /// <summary>
    /// Deletes a given Boundary by ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> DeleteById(int id);

    /// <summary>
    /// Returns a given Boundary
    /// </summary>
    /// <param name="id">The primary key of the Boundary</param>
    /// <param name="throwOnNotFound">Whether we should throw an exception if we don't find them</param>
    /// <returns></returns>
    /// <exception cref="EntityNotFoundException ">Throws when there isn't a matching Boundary</exception>
    Task<Boundary?> GetById(int id, bool throwOnNotFound);

    /// <summary>
    /// Gets all boundaries.
    /// </summary>
    /// <returns>A list of all boundaries.</returns>
    Task<List<Boundary>> GetAllBoundaries();

    /// <summary>
    /// Determines whether a boundary is associated with any product layer.
    /// </summary>
    /// <param name="boundaryId">The boundary ID.</param>
    /// <returns><c>true</c> if the boundary is associated with a product layer else returns <c>false</c>.</returns>
    Task<bool> IsAssociatedWithProductLayer(int boundaryId);

    /// <summary>
    /// Determines whether the given boundary name already exists.
    /// </summary>
    /// <param name="name"></param>
    /// <returns><c>true</c> if the boundary already exists else <c>false</c>.</returns>
    Task<bool> NameExists(string name);
}
