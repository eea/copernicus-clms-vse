using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IValidationStepRepository
{
    /// <summary>
    /// Creates a collection of job steps for a given job
    /// </summary>
    /// <param name="jobId"></param>
    /// <param name="validationSteps"></param>
    /// <returns></returns>
    Task<bool> BulkInsertValidationSteps(ValidationStep[] validationSteps);

    /// <summary>
    /// Updates the status of a job step. To be used when marking manual steps as complete / incomplete
    /// </summary>
    /// <param name="id">The primary key of the Job step</param>
    /// <param name="status">The new status for the job step</param>
    /// <returns>The updated job step</returns>
    /// <exception cref="EntityNotFoundException">Throws when there isn't a matching Job step</exception>
    Task<ValidationStep> UpdateValidationStepStatus(int id, Status status);

    /// <summary>
    /// Returns a list of all job steps
    /// </summary>
    /// <param name="jobId">The parent job id</param>
    /// <returns>Returns all job steps for a given job in the database</returns>
    Task<List<ValidationStep>> GetValidationStepsByValidationJobId(int jobId);

    /// <summary>
    /// Returns a validation job step by its ID.
    /// </summary>
    /// <param name="validationStepId"></param>
    /// <returns>Returns a job step</returns>
    Task<ValidationStep> GetValidationStepById(int validationStepId);
}
