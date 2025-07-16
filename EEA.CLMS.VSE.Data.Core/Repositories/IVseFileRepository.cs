using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IVseFileRepository
{
    /// <summary>
    /// Creates and returns a VSEFile from the datastore
    /// </summary>
    /// <returns></returns>
    Task<VSEFile> Create(VSEFile file);

    /// <summary>
    /// Deletes a given VSEFile by ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> DeleteById(int id);

    /// <summary>
    /// Returns a given VSEFile
    /// </summary>
    /// <param name="id">The primary key of the file</param>
    /// <param name="throwOnNotFound">Whether we should throw an exception if we don't find them</param>
    /// <returns></returns>
    /// <exception cref="EntityNotFoundException ">Throws when there isn't a matching VSEFile</exception>
    Task<VSEFile?> GetById(int id, bool throwOnNotFound);
}
