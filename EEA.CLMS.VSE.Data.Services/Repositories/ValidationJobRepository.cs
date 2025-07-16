using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ValidationJobRepository : IValidationJobRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ValidationJobRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }


    public async Task<ValidationJob> Create(ValidationJob validationJob)
    {
        var createdValidationJob = _applicationDbContext.ValidationJobs.Add(validationJob);

        await _applicationDbContext.SaveChangesAsync();

        return createdValidationJob.Entity;
    }

    public async Task<ValidationJob> UpdateValidationJobStatus(int id, Status status)
    {
        var existingValidationJob = await _applicationDbContext.ValidationJobs.FirstOrDefaultAsync(p => p.ValidationJobId == id);

        if (existingValidationJob == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        existingValidationJob.JobStatus = status;
        if (status == Status.Complete)
        {
            existingValidationJob.CompletedAt = DateTime.UtcNow;
        }

        // The CreatedAt Kind comes back as unspecified, possibly because the database type is 'timestamp without time zone'
        // So, we must specify it as UTC here or else we get the following error:
        // "System.ArgumentException: Cannot write DateTime with Kind=Unspecified to PostgreSQL type 'timestamp with time zone', only UTC is supported."
        if (existingValidationJob.CreatedAt.Kind == DateTimeKind.Unspecified)
        {
            existingValidationJob.CreatedAt = DateTime.SpecifyKind(existingValidationJob.CreatedAt, DateTimeKind.Utc);
        }

        _applicationDbContext.ValidationJobs.Update(existingValidationJob);
        await _applicationDbContext.SaveChangesAsync();

        return existingValidationJob;
    }

    public async Task<bool> AddOrRemoveJobSupportingDocumentation(int id, List<int> fileIds)
    {
        var currentFileIds = await _applicationDbContext
            .ValidationJobFiles
            .AsNoTracking()
            .Include(x => x.File)
            .Where(x => x.ValidationJobId == id && x.File.FileType == FileType.SupportingDocumentation)
            .Select(x => x.VseFileId)
            .ToListAsync();

        var fileIdsToAdd = fileIds.Except(currentFileIds);
        var fileIdsToRemove = currentFileIds.Except(fileIds);

        foreach (var fileToAdd in fileIdsToAdd.Select(x => new ValidationJobFile { ValidationJobId = id, VseFileId = x }))
        {
            _applicationDbContext.ValidationJobFiles.Add(fileToAdd);
        }
        foreach (int fileIdToRemove in fileIdsToRemove)
        {
            var fileToRemove = await _applicationDbContext.ValidationJobFiles.FindAsync(id, fileIdToRemove);
            if (fileToRemove != null)
            {
                _applicationDbContext.ValidationJobFiles.Remove(fileToRemove);
            }
        }
        await _applicationDbContext.SaveChangesAsync();

        //TODO are we clearing VSEFile table too? What about blob storage?
        return true;
    }

    public async Task<bool> UpsertFileForJob(int id, int? fileId, FileType fileType)
    {
        var currentFile = await _applicationDbContext
            .ValidationJobFiles
            .Include(x => x.File)
            .Where(x => x.ValidationJobId == id && x.File.FileType == fileType)
            .FirstOrDefaultAsync();

        if (currentFile == null && fileId.HasValue)
        {
            var newFile = new ValidationJobFile { VseFileId = fileId.Value, ValidationJobId = id };
            _applicationDbContext.ValidationJobFiles.Add(newFile);
        }
        else if (currentFile != null && currentFile.VseFileId != fileId)
        {
            _applicationDbContext.ValidationJobFiles.Remove(currentFile);

            if (fileId.HasValue)
            {
                var newFile = new ValidationJobFile { VseFileId = fileId.Value, ValidationJobId = id };
                _applicationDbContext.ValidationJobFiles.Add(newFile);
            }
        }

        await _applicationDbContext.SaveChangesAsync();

        //TODO are we clearing VSEFile table too? What about blob storage?
        return true;
    }

    public async Task<ValidationJob?> GetById(int id, bool throwOnNotFound)
    {
        var validationJob = await _applicationDbContext
            .ValidationJobs
            .Include(b => b.ProductLayer)
            .Include(b => b.ValidationDatasetVersion)
            .Include(b => b.ValidationModule)
            .Include(b => b.ValidationJobFiles)
            .ThenInclude(vjf => vjf.File)
            .FirstOrDefaultAsync(b => b.ValidationJobId == id);

        if (throwOnNotFound && validationJob == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        return validationJob;
    }

    public Task<int> GetCountOfAllValidationJobs()
    {
        return _applicationDbContext.ValidationJobs.CountAsync();
    }

    public async Task<List<ValidationJobDisplay>> GetPageOfValidationJobs(int pageIndex, int pageSize, string sorting = "", bool sortAscending = false, List<(string Column, object? Value)>? filters = null)
    {
        var query = _applicationDbContext
            .ValidationJobDisplays;

        IOrderedQueryable<ValidationJobDisplay> orderedQuery;
        switch (sorting)
        {
            case "ProductLayerType":
                orderedQuery = sortAscending ? query.OrderBy(x => x.FormattedProductLayerName) : query.OrderByDescending(x => x.FormattedProductLayerName);
                break;
            case "Status":
                orderedQuery = sortAscending ? query.OrderBy(x => x.JobStatus) : query.OrderByDescending(x => x.JobStatus);
                break;
            case "StartDate":
            default:
                orderedQuery = sortAscending ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
                break;
        }

        if (filters != null && filters.Any())
        {
            var filteredQuery = orderedQuery.Where(x => 1 == 1);
            foreach (var filter in filters)
            {
                switch (filter.Column)
                {
                    case "ProductLayerType":
                        if (filter.Value != null && !string.IsNullOrWhiteSpace(filter.Value.ToString()))
                        {
                            filteredQuery = filteredQuery.Where(x => x.FormattedProductLayerName.ToLower().Contains(filter.Value.ToString()!.ToLower()));
                        }
                        break;
                    case "Status":
                        if (filter.Value != null && !string.IsNullOrEmpty(filter.Value.ToString()))
                        {
                            Enum.TryParse(filter.Value.ToString(), out Status status);
                            filteredQuery = filteredQuery.Where(x => x.JobStatus == status);
                        }
                        break;
                    case "StartDate":
                        if (filter.Value != null && !string.IsNullOrEmpty(filter.Value.ToString()))
                        {
                            var dateTime = DateTime.ParseExact(filter.Value.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                            dateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
                            filteredQuery = filteredQuery.Where(x => x.CreatedAt.Date == dateTime.Date);
                        }
                        break;
                }
            }

            return await filteredQuery
                .Skip(pageIndex * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
        return await orderedQuery.Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public Task<int> GetCountOfAllValidationJobsForUser(string userId)
    {
        return _applicationDbContext.ValidationJobs.CountAsync(x => x.CreatedBy == userId);
    }

    public Task<List<ValidationJob>> GetPageOfValidationJobsForUser(string userId, int pageIndex, int pageSize)
    {
        return _applicationDbContext
            .ValidationJobs
            .Include(x => x.ProductLayer)
            .OrderByDescending(p => p.CreatedAt)
            .Where(x => x.CreatedBy == userId)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    [ExcludeFromCodeCoverage]
    public async Task<bool> DeleteAllValidationJobs()
    {
        //WARNING: only to be used by test cases
        _applicationDbContext.ValidationJobFiles.RemoveRange(_applicationDbContext.ValidationJobFiles);
        _applicationDbContext.ValidationJobs.RemoveRange(_applicationDbContext.ValidationJobs);
        await _applicationDbContext.SaveChangesAsync();
        return true;
    }
}
