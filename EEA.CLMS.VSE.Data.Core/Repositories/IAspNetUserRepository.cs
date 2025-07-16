using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IAspNetUserRepository
{
    /// <summary>
    /// Creates and returns an IUser in the data store
    /// </summary>
    /// <returns></returns>
    Task<AspNetUser> Create(AspNetUser aspNetUser);

    /// <summary>
    /// Deletes a given user by ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> DeleteById(string id);

    /// <summary>
    /// Returns a given AspnetUser
    /// </summary>
    /// <param name="id">The primary key of the user</param>
    /// <param name="throwOnNotFound">Whether we should throw an exception if we don't find them</param>
    /// <returns></returns>
    /// <exception cref="EntityNotFoundException ">Throws when there isn't a matching user</exception>
    Task<AspNetUser?> GetById(string id, bool throwOnNotFound);

    /// <summary>
    /// Returns all active users (i.e. not soft-deleted) from the data store
    /// </summary>
    /// <returns></returns>
    Task<List<AspNetUser>> GetAll();

    /// <summary>
    /// Updates an existing IUser in the data store
    /// </summary>
    /// <returns></returns>
    /// <exception cref="ArgumentException ">Throws when there isn't a matching user</exception>
    Task<AspNetUser> Update(AspNetUser aspNetUser);

    /// <summary>
    /// Updates the
    /// </summary>
    /// <param name="normalisedUsername"></param>
    /// <param name="lastLogin"></param>
    /// <returns></returns>
    Task<bool> UpdateLastLoginByNormalisedUsername(string normalisedUsername, DateTime lastLogin);
}
