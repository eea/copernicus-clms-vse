using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ActivityRepository : IActivityRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ActivityRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<Activity> Create(Activity activity)
    {
        var createdActivity = _applicationDbContext.Activities.Add(activity);

        await _applicationDbContext.SaveChangesAsync();

        return createdActivity.Entity;
    }

    public async Task<Activity?> GetById(int id, bool throwOnNotFound)
    {
        var activity = await _applicationDbContext
            .Activities
            .Include(x => x.ProductLayer)
            .Include(x => x.ProductLayerValidationStepConfiguration)
            .Include(x => x.ValidationDataset)
            .Include(x => x.ValidationJob)
            .Include(x => x.ValidationStep)
            .Include(x => x.VseFile)
            .FirstOrDefaultAsync(b => b.ActivityId == id);

        if (throwOnNotFound && activity == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        return activity;
    }

    public Task<int> GetCountOfAllActivities()
    {
        return _applicationDbContext
            .Activities.CountAsync();
    }

    public async Task<int> GetCountOfAllActivitiesForValidationDataset(int validationDatasetId)
    {
        var productLayerId = await _applicationDbContext.ValidationDatasets.Where(x => x.ValidationDatasetId == validationDatasetId).Select(x => x.ProductLayerId).FirstOrDefaultAsync();
        return await _applicationDbContext
            .Activities.CountAsync(x => x.ValidationDatasetId == validationDatasetId || x.ProductLayerId == productLayerId);
    }

    public async Task<int> GetCountOfAllActivitiesForValidationJob(int validationJobId)
    {
        var steps = await _applicationDbContext.ValidationSteps.Where(x => x.ValidationJobId == validationJobId).Select(x => x.ValidationStepId).ToListAsync();
        return await _applicationDbContext
            .Activities.CountAsync(x => x.ValidationJobId == validationJobId || (x.ValidationStepId.HasValue && steps.Contains(x.ValidationStepId.Value)));
    }

    public Task<List<Activity>> GetPageOfActivities(int pageIndex, int pageSize)
    {
        return _applicationDbContext
            .Activities
            .Include(x => x.ProductLayer)
            .Include(x => x.ProductLayerValidationStepConfiguration)
            .Include(x => x.ValidationDataset)
            .Include(x => x.ValidationJob)
            .Include(x => x.ValidationStep)
            .Include(x => x.VseFile)
            .OrderByDescending(x => x.CreatedAt)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<List<Activity>> GetPageOfActivitiesForValidationDataset(int validationDatasetId, int pageIndex, int pageSize)
    {
        var productLayerId = await _applicationDbContext.ValidationDatasets.Where(x => x.ValidationDatasetId == validationDatasetId).Select(x => x.ProductLayerId).FirstOrDefaultAsync();
        return await _applicationDbContext
            .Activities
            .Include(x => x.ProductLayer)
            .Include(x => x.ProductLayerValidationStepConfiguration)
            .Include(x => x.ValidationDataset)
            .Include(x => x.ValidationJob)
            .Include(x => x.ValidationStep)
            .Include(x => x.VseFile)
            .Where(x => x.ValidationDatasetId == validationDatasetId || x.ProductLayerId == productLayerId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<List<Activity>> GetPageOfActivitiesForValidationJob(int validationJobId, int pageIndex, int pageSize)
    {
        var steps = await _applicationDbContext.ValidationSteps.Where(x => x.ValidationJobId == validationJobId).Select(x => x.ValidationStepId).ToListAsync();
        return await _applicationDbContext
            .Activities
            .Include(x => x.ProductLayer)
            .Include(x => x.ProductLayerValidationStepConfiguration)
            .Include(x => x.ValidationDataset)
            .Include(x => x.ValidationJob)
            .Include(x => x.ValidationStep)
            .Include(x => x.VseFile)
            .Where(x => x.ValidationJobId == validationJobId || (x.ValidationStepId.HasValue && steps.Contains(x.ValidationStepId.Value)))
            .OrderByDescending(x => x.CreatedAt)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }
}
