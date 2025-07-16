using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IValidationJobRepository
{
    /// <summary>
    /// Creates and returns a Job from the datastore
    /// </summary>
    /// <returns></returns>
    Task<ValidationJob> Create(ValidationJob validationJob);

    /// <summary>
    /// Updates a Job status and returns from the datastore
    /// </summary>
    /// <returns></returns>
    Task<ValidationJob> UpdateValidationJobStatus(int id, Status status);

    /// <summary>
    /// Creates and updates a document attached to a job. Only for use with single-select file controls (i.e. not supporting
    /// documentation)
    /// as multiple files of the same type will be overwritten.
    /// </summary>
    /// <param name="id">The ID of the job to update</param>
    /// <param name="fileId">The file ID to be attached to the job</param>
    /// <param name="fileType">The type of file, used to determine if an existing file is to be overwritten</param>
    /// <returns></returns>
    Task<bool> UpsertFileForJob(int id, int? fileId, FileType fileType);

    /// <summary>
    /// Creates ValidationJobFiles for supporting documents to be attached to a job.
    /// Any existing ValidationJobFiles associated with a given job not included in "fileIds" will be deleted.
    /// </summary>
    /// <param name="id">The ID of the job to update</param>
    /// <param name="fileIds">
    /// The list of file IDs to be attached to the job. Note, any IDs present in the database but not in
    /// the provided parameter will be deleted.
    /// </param>
    /// <returns></returns>
    Task<bool> AddOrRemoveJobSupportingDocumentation(int id, List<int> fileIds);


    /// <summary>
    /// Returns a given Job
    /// </summary>
    /// <param name="id">The primary key of the Job</param>
    /// <param name="throwOnNotFound">Whether we should throw an exception if we don't find them</param>
    /// <returns></returns>
    /// <exception cref="EntityNotFoundException">Throws when there isn't a matching Job</exception>
    Task<ValidationJob?> GetById(int id, bool throwOnNotFound);


    /// <summary>
    /// Gets a paged result of jobs based on the supplied index
    /// </summary>
    /// <returns>A list of jobs.</returns>
    Task<List<ValidationJobDisplay>> GetPageOfValidationJobs(int pageIndex, int pageSize, string sorting = "", bool sortAscending = false, List<(string Column, object? Value)>? filters = null);

    /// <summary>
    /// Returns a total count of all items which exist in the repository
    /// </summary>
    Task<int> GetCountOfAllValidationJobs();

    /// <summary>
    /// Gets a paged result of jobs created by the passed userId, based on the supplied index
    /// </summary>
    /// <returns>A list of jobs.</returns>
    Task<List<ValidationJob>> GetPageOfValidationJobsForUser(string userId, int pageIndex, int pageSize);

    /// <summary>
    /// Returns a total count of all jobs which exist in the repository created by the passed userId.
    /// </summary>
    Task<int> GetCountOfAllValidationJobsForUser(string userId);


    /// <summary>
    /// NOTE: Only to be used by test cases for clearing test data, never use this in production code.
    /// </summary>
    Task<bool> DeleteAllValidationJobs();
}
