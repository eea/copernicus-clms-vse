using EEA.CLMS.VSE.Core.ServiceData;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with activities
/// </summary>
public interface IActivityService
{
    /// <summary>
    /// Retrieves a page/subset of activities associated with a validation dataset in a format for display on the
    /// website.
    /// </summary>
    /// <param name="validationDatasetId">The ID of the validation dataset.</param>
    /// <param name="pageNumber"></param>
    /// <param name="pageSize"></param>
    /// <returns>A PaginatedResult of the activities associated with the validation dataset formatted for display</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    public Task<PaginatedResult<ActivityDisplay>> GetPaginatedActivitiesForValidationDataset(int validationDatasetId, int pageNumber, int pageSize);

    /// <summary>
    /// Retrieves a page/subset of activities associated with a validation job and its individual steps in a format for display
    /// on the
    /// website.
    /// </summary>
    /// <param name="jobId">The ID of the validation job.</param>
    /// <param name="pageNumber"></param>
    /// <param name="pageSize"></param>
    /// <returns>
    /// A PaginatedResult of the activities associated with the validation job, including those relating to individual
    /// steps, formatted for display
    /// </returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    public Task<PaginatedResult<ActivityDisplay>> GetPaginatedActivitiesForValidationJob(int jobId, int pageNumber, int pageSize);

    /// <summary>
    /// Gets a page/subset of activities.
    /// </summary>
    /// <param name="pageNumber"></param>
    /// <param name="pageSize"></param>
    /// <returns>A PaginatedResult of the activities</returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    public Task<PaginatedResult<ActivityDisplay>> GetPaginatedActivities(int pageNumber, int pageSize);

    /// <summary>
    /// Creates an activity associated with a product layer.
    /// </summary>
    /// <param name="activityType">The type of activity</param>
    /// <param name="productLayerId">The product layer ID</param>
    /// <param name="productLayerValidationStepConfigurationId">The individual step ID</param>
    /// <returns>A ViewModel of the created Activity</returns>
    Task<ActivityDisplay> CreateActivityForProductLayer(ActivityType activityType, int productLayerId, int productLayerValidationStepConfigurationId);

    /// <summary>
    /// Creates an activity associated with a validation dataset.
    /// </summary>
    /// <param name="activityType">The type of activity</param>
    /// <param name="validationDatasetId">The validation dataset ID</param>
    /// <param name="validationDatasetVersionId">
    /// Optional: The validation dataset version ID. Should be used on all dataset
    /// activities besides creation
    /// </param>
    /// <param name="fileId">Optional: The associated file if the activityType is UploadFile</param>
    /// <returns>A ViewModel of the created Activity</returns>
    Task<ActivityDisplay> CreateActivityForValidationDataset(ActivityType activityType, int validationDatasetId, int? validationDatasetVersionId = null, int? fileId = null, string? comment = null);


    /// <summary>
    /// Creates an activity associated with a validation job.
    /// </summary>
    /// <param name="activityType">The type of activity</param>
    /// <param name="validationJobId">The validation job ID</param>
    /// <param name="fileId">Optional: The associated file if the activityType is UploadFile</param>
    /// <returns>A ViewModel of the created Activity</returns>
    Task<ActivityDisplay> CreateActivityForValidationJob(ActivityType activityType, int validationJobId, int? fileId = null);


    /// <summary>
    /// Creates an activity associated with an individual validation step.
    /// </summary>
    /// <param name="activityType">The type of activity</param>
    /// <param name="validationJobId">The related validation job</param>
    /// <param name="validationStepId">The validation step ID</param>
    /// <param name="comment">Any additional comment for the step</param>
    /// <returns>A ViewModel of the created Activity</returns>
    Task<ActivityDisplay> CreateActivityForValidationStep(ActivityType activityType, int validationJobId, int validationStepId, string? comment = null);

    /// <summary>
    /// Gets the associated FileDisplay for an activity.
    /// </summary>
    /// <param name="activityId">The ID of activity</param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">Thrown when there is an issue accessing the database</exception>
    Task<FileDisplay> GetFileDisplayForActivity(int activityId);
}
