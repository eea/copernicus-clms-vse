using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IValidationModuleRepository
{
    /// <summary>
    /// Creates and returns a module from the datastore. NOTE - only to be used for testing, the website should not be able to
    /// create new modules generally.
    /// </summary>
    /// <returns></returns>
    Task<ValidationModule> Create(ValidationModule validationModule);

    /// <summary>
    /// Returns a validation module based on it's primary key
    /// </summary>
    /// <param name="validationModuleId"></param>
    /// <returns></returns>
    Task<ValidationModule> GetValidationModuleById(int validationModuleId);

    /// <summary>
    /// Returns a list of all modules
    /// </summary>
    /// <returns>Returns all modules in the database</returns>
    Task<List<ValidationModule>> GetAll();
}
