using Microsoft.EntityFrameworkCore;
using System.Linq;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ValidationDatasetRepository : IValidationDatasetRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ValidationDatasetRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<int> Create(ValidationDataset validationDataset)
    {
        var createdValidationDataset = _applicationDbContext.ValidationDatasets.Add(validationDataset);
        await _applicationDbContext.SaveChangesAsync();
        return createdValidationDataset.Entity.ValidationDatasetId;
    }

    public async Task<bool> DeleteById(int id)
    {
        var validationDatasetToDelete = await _applicationDbContext
            .ValidationDatasets
            .FirstOrDefaultAsync(p => p.ValidationDatasetId == id);

        if (validationDatasetToDelete == null)
        {
            return false;
        }

        // Get all the validation dataset versions for the given dataset
        var validationDatasetVersionsToDelete = await _applicationDbContext
            .ValidationDatasetVersions
            .Include(x => x.PlausibilityValidationFile)
            .Include(x => x.BlindValidationFile)
            .Where(p => p.ValidationDatasetId == id)
            .ToListAsync();

        // Get the list of version IDs and VSEFile IDs
        var versionIds = validationDatasetVersionsToDelete.Select(v => v.ValidationDatasetVersionId).ToList();
        var vseFileIds = validationDatasetVersionsToDelete
            .SelectMany(v => new int?[] { v.PlausibilityValidationFileId, v.BlindValidationFileId })
            .Where(id => id.HasValue)
            .Select(id => id.Value)
            .ToList();

        // Get all activities related to the dataset ID, version IDs or VSEFile IDs
        var activitiesToDelete = await _applicationDbContext
            .Activities
            .Where(a =>
                a.ValidationDatasetId == id ||
                (a.ValidationDatasetVersionId.HasValue && versionIds.Contains(a.ValidationDatasetVersionId.Value)) ||
                (a.VseFileId.HasValue && vseFileIds.Contains(a.VseFileId.Value))
            )
            .ToListAsync();

        // Remove all activities
        if (activitiesToDelete.Any())
        {
            _applicationDbContext.Activities.RemoveRange(activitiesToDelete);
        }

        // Remove VSEFiles associated with each ValidationDatasetVersion
        foreach (var version in validationDatasetVersionsToDelete)
        {
            var plausibilityFile = version.PlausibilityValidationFile;
            if (plausibilityFile != null)
            {
                _applicationDbContext.VseFile.Remove(plausibilityFile);
            }

            var blindFile = version.BlindValidationFile;
            _applicationDbContext.VseFile.Remove(blindFile);
        }

        // Remove all versions
        if (validationDatasetVersionsToDelete.Any())
        {
            _applicationDbContext.ValidationDatasetVersions.RemoveRange(validationDatasetVersionsToDelete);
        }

        // Remove the validation dataset itself
        _applicationDbContext.ValidationDatasets.Remove(validationDatasetToDelete);

        // Save all changes to the database
        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<ValidationDataset?> GetById(int id, bool throwOnNotFound)
    {
        var validationDataset = await _applicationDbContext
            .ValidationDatasets
            .Include(x => x.ValidationDatasetVersions)
                .ThenInclude(x => x.BlindValidationFile)
            .Include(x => x.ValidationDatasetVersions)
                .ThenInclude(x => x.PlausibilityValidationFile)
            .Include(x => x.ProductLayer)
            .FirstOrDefaultAsync(p => p.ValidationDatasetId == id);

        if (throwOnNotFound && validationDataset == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        return validationDataset;
    }

    public async Task<ValidationDataset?> GetByProductLayerId(int productLayerId, bool throwOnNotFound)
    {
        var validationDataset = await _applicationDbContext
            .ValidationDatasets
            .Include(x => x.ValidationDatasetVersions)
                .ThenInclude(x => x.BlindValidationFile)
            .Include(x => x.ValidationDatasetVersions)
                .ThenInclude(x => x.PlausibilityValidationFile)
            .Include(x => x.ValidationDatasetVersions)
                .ThenInclude(x => x.Activities)
            .Include(x => x.ProductLayer)
            .FirstOrDefaultAsync(p => p.ProductLayerId == productLayerId);

        if (throwOnNotFound && validationDataset == null)
        {
            throw new EntityNotFoundException(productLayerId.ToString());
        }

        return validationDataset;
    }

    public async Task<ValidationDatasetVersion> CreateValidationDatasetVersion(ValidationDatasetVersion validationDatasetVersion)
    {
        var existingValidationDataset = await _applicationDbContext.ValidationDatasets.FirstOrDefaultAsync(p => p.ValidationDatasetId == validationDatasetVersion.ValidationDatasetId);
        if (existingValidationDataset == null)
        {
            throw new EntityNotFoundException(validationDatasetVersion.ValidationDatasetId.ToString());
        }
        var createdValidationDatasetVersion = _applicationDbContext.ValidationDatasetVersions.Add(validationDatasetVersion);
        await _applicationDbContext.SaveChangesAsync();
        return createdValidationDatasetVersion.Entity;
    }

    public Task<List<ValidationDataset>> GetPageOfValidationDatasets(int pageIndex, int pageSize)
    {
        return _applicationDbContext
            .ValidationDatasets
            .Include(x => x.ProductLayer)
                .ThenInclude(x => x.ProductLayerValidationStepConfigurations)
            .Include(x => x.ValidationDatasetVersions)
                .ThenInclude(x => x.ValidationJobs)
            .Include(x => x.ValidationJobs)
            .OrderBy(p => p.ProductLayer.ProductLayerName)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public Task<int> GetCountOfAllValidationDatasets()
    {
        // returns a total count of all product layers in the database, as there's no soft deletion of product layers
        return _applicationDbContext.ValidationDatasets.CountAsync();
    }
}
