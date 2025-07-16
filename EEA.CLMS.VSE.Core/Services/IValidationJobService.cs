using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with validation jobs / steps
/// </summary>
public interface IValidationJobService
{
    /// <summary>
    /// Gets a page/subset of validation job displays
    /// </summary>
    /// <param name="pageNumber">The page to retrieve jobs for</param>
    /// <param name="pageSize">The number of jobs to retrieve</param>
    /// <returns>A PaginatedResult of the validation job displays</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<PaginatedResult<JobDisplay>> GetPaginatedDisplayValidationJobs(int pageNumber, int pageSize, string sorting = "", bool sortAscending = false, List<(string Column, object? Value)>? filters = null);

    /// <summary>
    /// Gets a page/subset of validation job displays for the current logged-in user.
    /// </summary>
    /// <param name="pageNumber">The page to retrieve jobs for</param>
    /// <param name="pageSize">The number of jobs to retrieve</param>
    /// <returns>A PaginatedResult of the validation job displays</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<PaginatedResult<JobDisplayForHomePage>> GetDisplayValidationJobsForCurrentUser(int pageNumber, int pageSize);

    /// <summary>
    /// Creates a new validation job.
    /// </summary>
    /// <param name="inputModel">The input model containing details for the validation job.</param>
    /// <returns>The ID of the created validation job.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<int> CreateValidationJob(JobInputModel inputModel);


    /// <summary>
    /// Attaches a file to a validation job. If the fileType is not SupportingDocumentation, the existing file will be
    /// overwritten.
    /// </summary>
    /// <param name="validationJobId">The ID of the job.</param>
    /// <param name="vseFileId">The ID of the file to be attached.</param>
    /// <param name="fileType">The file type.</param>
    /// <returns>The ID of the updated validation job.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    /// <exception cref="ArgumentException">Thrown when the validation job with the specified ID does not exist.</exception>
    Task AddFileToValidationJob(int validationJobId, int vseFileId, FileType fileType);

    /// <summary>
    /// Removes a file from a validation job.
    /// </summary>
    /// <param name="validationJobId">The ID of the job.</param>
    /// <param name="fileType">The file type.</param>
    /// <param name="vseFileId">
    /// The ID of the file to be removed. Only needed for SupportingDocumentation, where the File ID
    /// could be one of many.
    /// </param>
    /// <returns>The ID of the updated validation job.</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    /// <exception cref="ArgumentException">Thrown when the validation job with the specified ID does not exist.</exception>
    Task RemoveFileFromValidationJob(int validationJobId, FileType fileType, int? vseFileId = null);

    /// <summary>
    /// Changes a validation job status to Complete.
    /// </summary>
    /// <param name="validationJobId">The ID of the validation job to update</param>
    /// <returns>True if successful</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    /// <exception cref="ArgumentException">Thrown when the validation job with the specified ID does not exist.</exception>
    Task<bool> FinaliseValidationJob(int validationJobId);

    /// <summary>
    /// Changes a validation job status to Aborted.
    /// </summary>
    /// <param name="validationJobId">The ID of the validation job to abort</param>
    /// <returns>True if successful</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    /// <exception cref="ArgumentException">Thrown when the validation job with the specified ID does not exist.</exception>
    Task<bool> AbortValidationJob(int validationJobId);

    /// <summary>
    /// Gets the current values for fields on the job management page.
    /// </summary>
    /// <param name="validationJobId">The ID of the validation job.</param>
    /// <returns>
    /// An instance of <see cref="JobEditInfo" />.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when the validation job is not found.</exception>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<JobEditInfo> GetValidationJobEditInfo(int validationJobId);

    /// <summary>
    /// Gets the current values for job steps on the job management page.
    /// </summary>
    /// <param name="validationJobId">The ID of the validation job.</param>
    /// <returns>
    /// An instance of <see cref="JobEditInfo" />.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when the validation job is not found.</exception>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    public Task<List<JobStepDisplay>> GetValidationJobStepInfo(int validationJobId);


    /// <summary>
    /// Updates the status of the chosen manual validation step.
    /// </summary>
    /// <param name="validationJobId">The ID of the validation job</param>
    /// <param name="validationStepId">The ID of the validation step.</param>
    /// <param name="complete">Whether the step is being marked as complete or incomplete.</param>
    /// <returns>True if successful</returns>
    /// <exception cref="ArgumentException">Thrown when the validation step is not found, or not available to be edited.</exception>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<bool> ChangeStepStatus(int validationJobId, int validationStepId, bool complete);

    /// <summary>
    /// Adds a comment to the chosen validation step.
    /// </summary>
    /// <param name="validationJobId">The ID of the validation job</param>
    /// <param name="validationStepId">The ID of the validation step.</param>
    /// <param name="comment">The text comment.</param>
    /// <returns>True if successful</returns>
    /// <exception cref="ArgumentException">Thrown when the validation step is not found, or not available to be edited.</exception>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database.</exception>
    Task<bool> AddCommentToJobStep(int validationJobId, int validationStepId, string comment);

    /// <summary>
    /// Returns the files associated with a validation job step.
    /// </summary>
    /// <param name="validationJobStepId"></param>
    /// <returns></returns>
    Task<List<JobStepFileDisplay>> GetJobStepFiles(int validationJobStepId);
}
