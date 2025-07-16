using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IActivityRepository
{
    /// <summary>
    /// Creates and returns a Activity from the datastore
    /// </summary>
    /// <returns></returns>
    Task<Activity> Create(Activity file);

    /// <summary>
    /// Returns a given Activity
    /// </summary>
    /// <param name="id">The primary key of the Activity</param>
    /// <param name="throwOnNotFound">Whether we should throw an exception if we don't find them</param>
    /// <returns></returns>
    /// <exception cref="EntityNotFoundException ">Throws when there isn't a matching Activity</exception>
    Task<Activity?> GetById(int id, bool throwOnNotFound);

    /// <summary>
    /// Gets a paged result of activities based on the supplied index
    /// </summary>
    /// <returns>A list of activities.</returns>
    Task<List<Activity>> GetPageOfActivities(int pageIndex, int pageSize);

    /// <summary>
    /// Returns a total count of all items which exist in the repository
    /// </summary>
    Task<int> GetCountOfAllActivities();
    /// <summary>
    /// Gets a paged result of activities associated with a job based on the supplied index
    /// </summary>
    /// <returns>A list of activities.</returns>
    Task<List<Activity>> GetPageOfActivitiesForValidationJob(int validationJobId, int pageIndex, int pageSize);

    /// <summary>
    /// Returns a total count of all items which exist in the repository associated with a job
    /// </summary>
    Task<int> GetCountOfAllActivitiesForValidationJob(int validationJobId);
    /// <summary>
    /// Gets a paged result of activities associated with a dataset based on the supplied index
    /// </summary>
    /// <returns>A list of activities.</returns>
    Task<List<Activity>> GetPageOfActivitiesForValidationDataset(int validationDatasetId, int pageIndex, int pageSize);

    /// <summary>
    /// Returns a total count of all items which exist in the repository associated with a dataset
    /// </summary>
    Task<int> GetCountOfAllActivitiesForValidationDataset(int validationDatasetId);
}
