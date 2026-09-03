using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Services;

[ExcludeFromCodeCoverage]
public class ValidationDatasetService : IValidationDatasetService
{
    private readonly IValidationDatasetRepository _validationDatasetRepository;
    private readonly IFileService _fileService;
    private readonly IValidationModuleRepository _validationModuleRepository;
    private readonly IActivityService _activityService;
    
    public ValidationDatasetService(IValidationDatasetRepository validationDatasetRepository, IFileService fileService, IValidationModuleRepository validationModuleRepository,
        IActivityService activityService)
    {
        _validationDatasetRepository = validationDatasetRepository;
        _fileService = fileService;
        _validationModuleRepository = validationModuleRepository;
        _activityService = activityService;
    }

    public async Task<Dictionary<int, string>> GetAllValidationAlgorithmNameAndIds()
    {
        var validationAlgos = await _validationModuleRepository.GetAll();
        var results = new Dictionary<int, string>();

        bool latest = true;
        foreach (var algo in validationAlgos.OrderByDescending(a => a.Version))
        {
            results.Add(algo.ValidationModuleId, algo.CreatedOn.GetFormattedVersion(algo.Version, latest));
            latest = false;
        }

        return results;
    }


    public async Task<Dictionary<int, string>> GetAllValidationDatasetVersionNameAndIds(int productLayerId, bool throwOnNotFound)
    {
        var validationDataset = await _validationDatasetRepository.GetByProductLayerId(productLayerId, throwOnNotFound);
        var results = new Dictionary<int, string>();

        if (validationDataset == null)
        {
            return results;
        }

        foreach (var version in validationDataset.ValidationDatasetVersions.ToList().OrderByDescending(a => a.Version))
        {
            var versionText = version.Version;
            //Every version should have 1, and exactly 1 comment associated
            var versionComment = version.Activities.FirstOrDefault(x => x.ActivityType == ActivityType.CommentAdded);
            if (!string.IsNullOrEmpty(versionComment?.Comment))
            {
                versionText += $" ({versionComment.Comment})";
            }
            results.Add(version.ValidationDatasetVersionId, versionText);
        }

        return results;
    }

    /// <summary>
    /// Get paged list of validation datasets, for display in a table
    /// </summary>
    /// <param name="pageNumber"></param>
    /// <param name="pageSize"></param>
    /// <returns></returns>
    public async Task<PaginatedResult<ValidationDatasetDisplay>> GetPaginatedDisplayValidationDatasets(int pageNumber, int pageSize)
    {
        // return a paged result from the database. The DAL expects a zero indexed item, so we decrement the pageNumber here
        var validationDatasets = await _validationDatasetRepository.GetPageOfValidationDatasets(pageNumber - 1, pageSize);
        int totals = await _validationDatasetRepository.GetCountOfAllValidationDatasets();

        var pagedResult = validationDatasets
            .Select(r => GetValidationDatasetDisplayForValidationDataset(r, populateStepCount: true, populateStartedValidationCount: true, populateActions: true))
            .ToList();

        return new PaginatedResult<ValidationDatasetDisplay>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    /// <summary>
    /// Delete a validation dataset. Will delete all associated versions. Will prevent deletion if the dataset has outstanding
    /// jobs.
    /// </summary>
    /// <param name="validationDatasetId"></param>
    /// <returns>True if successful, else false</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<bool> DeleteValidationDataset(int validationDatasetId)
    {
        // Check if there are any associated jobs
        var validationDataset = await _validationDatasetRepository.GetById(validationDatasetId, true);

        bool hasAssociatedJobs = validationDataset.ValidationJobs.Any();

        if (hasAssociatedJobs)
        {
            throw new InvalidOperationException("Cannot delete a validation dataset with associated jobs.");
        }

        return await _validationDatasetRepository.DeleteById(validationDatasetId);
    }

    /// <summary>
    /// Creates a new validation dataset object, as well as an initial version.
    /// </summary>
    /// <param name="validationDatasetInputModel"></param>
    /// <returns>The ID of the created dataset</returns>
    public async Task<int> CreateValidationDataset(ValidationDatasetInputModel validationDatasetInputModel)
    {
        // Map input model to the entity
        var validationDataset = new ValidationDataset
        {
            ProductLayerId = validationDatasetInputModel.ProductLayerId
        };

        int createdValidationDatasetId = await _validationDatasetRepository.Create(validationDataset);

        await _activityService.CreateActivityForValidationDataset(ActivityType.ValidationDatasetCreated, createdValidationDatasetId);

        //Create the initial version
        await UpdateValidationDataset(createdValidationDatasetId, validationDatasetInputModel);
        return createdValidationDatasetId;
    }

    /// <summary>
    /// The validation dataset table itself is not updated. Instead, this function creates new Versions and VersionFiles
    /// associated with the validation dataset.
    /// </summary>
    /// <param name="validationDatasetId"></param>
    /// <param name="validationDatasetEditModel"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public async Task<int> UpdateValidationDataset(int validationDatasetId, ValidationDatasetEditModel validationDatasetEditModel)
    {
        var dataset = await _validationDatasetRepository.GetById(validationDatasetId, true);
        if (dataset == null)
        {
            throw new ArgumentException("Validation dataset not found.");
        }

        var validationDatasetVersion = new ValidationDatasetVersion();
        validationDatasetVersion.ValidationDatasetId = validationDatasetId;
        validationDatasetVersion.CreatedAt = DateTime.UtcNow;
        validationDatasetVersion.PlausibilityValidationFileId = validationDatasetEditModel.PlausibilityValidationVseFileId;
        validationDatasetVersion.BlindValidationFileId = validationDatasetEditModel.BlindValidationVseFileId;
        validationDatasetVersion.MapColumn = validationDatasetEditModel.MapColumn;
        validationDatasetVersion.ValueColumn = validationDatasetEditModel.ValueColumn;

        int versionNumber = dataset.ValidationDatasetVersions.Count(x => x.CreatedAt.Date == validationDatasetVersion.CreatedAt.Date) + 1;
        validationDatasetVersion.Version = $"v{validationDatasetVersion.CreatedAt.ToString("yyyyMMdd")}.{versionNumber}";

        var createdValidationDatasetVersion = await _validationDatasetRepository.CreateValidationDatasetVersion(validationDatasetVersion);

        //Add relevant Activities
        var latestDatasetVersion = dataset.ValidationDatasetVersions.OrderByDescending(x => x.CreatedAt)
            .Where(x => x.ValidationDatasetVersionId != createdValidationDatasetVersion.ValidationDatasetVersionId).FirstOrDefault();
        if (latestDatasetVersion == null)
        {
            await _activityService.CreateActivityForValidationDataset(ActivityType.UploadFile, validationDatasetId, createdValidationDatasetVersion.ValidationDatasetVersionId, validationDatasetVersion.BlindValidationFileId);
            if(validationDatasetVersion.PlausibilityValidationFileId != null)
            {
                await _activityService.CreateActivityForValidationDataset(ActivityType.UploadFile, validationDatasetId, createdValidationDatasetVersion.ValidationDatasetVersionId, validationDatasetVersion.PlausibilityValidationFileId);
            }
        }
        else
        {
            if (validationDatasetVersion.BlindValidationFileId != latestDatasetVersion.BlindValidationFileId)
            {
                await _activityService.CreateActivityForValidationDataset(ActivityType.UploadFile, validationDatasetId, createdValidationDatasetVersion.ValidationDatasetVersionId, validationDatasetVersion.BlindValidationFileId);
            }
            if (validationDatasetVersion.PlausibilityValidationFileId.HasValue && validationDatasetVersion.PlausibilityValidationFileId != latestDatasetVersion.PlausibilityValidationFileId)
            {
                await _activityService.CreateActivityForValidationDataset(ActivityType.UploadFile, validationDatasetId, createdValidationDatasetVersion.ValidationDatasetVersionId, validationDatasetVersion.PlausibilityValidationFileId);
            }
        }

        // A comment is mandatory
        await _activityService.CreateActivityForValidationDataset(ActivityType.CommentAdded, validationDatasetId, createdValidationDatasetVersion.ValidationDatasetVersionId, null, validationDatasetEditModel.Comment);


        return validationDatasetId;
    }

    /// <summary>
    /// Gets the validation Dataset data for editing, using the most recent version.
    /// </summary>
    /// <param name="validationDatasetId"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public async Task<ValidationDatasetEditInfo> GetValidationDatasetEditInfo(int validationDatasetId)
    {
        var dataset = await _validationDatasetRepository.GetById(validationDatasetId, true);
        if (dataset == null)
        {
            throw new ArgumentException("Validation dataset not found.");
        }
        var latestVersion = dataset.ValidationDatasetVersions.OrderByDescending(x => x.CreatedAt).FirstOrDefault();
        var validationDatasetEditInfo = new ValidationDatasetEditInfo();

        validationDatasetEditInfo.ProductLayerName = dataset.ProductLayer.FormattedProductLayerName;
        validationDatasetEditInfo.ProductLayerType = dataset.ProductLayer.ProductLayerType;
        validationDatasetEditInfo.ValueName = latestVersion.ValueColumn;
        validationDatasetEditInfo.MapColumn = latestVersion.MapColumn;
        validationDatasetEditInfo.BlindValidationFile = _fileService.GetFileDisplayForFile(latestVersion.BlindValidationFile);

        if (latestVersion.PlausibilityValidationFile != null)
        {
            validationDatasetEditInfo.PlausibilityDataset = _fileService.GetFileDisplayForFile(latestVersion.PlausibilityValidationFile);
        }

        return validationDatasetEditInfo;
    }

    /// <summary>
    /// Returns a formatted ValidationDatasetDisplay based on a DAL POCO
    /// </summary>
    /// <param name="inputValidationDataset"></param>
    /// <param name="populateStepCount"></param>
    /// <param name="populateActions"></param>
    /// <returns></returns>
    internal ValidationDatasetDisplay GetValidationDatasetDisplayForValidationDataset(ValidationDataset inputValidationDataset, bool populateStepCount, bool populateStartedValidationCount, bool populateActions)
    {
        var lastCompletionTime = inputValidationDataset.ValidationDatasetVersions
            .SelectMany(x => x.ValidationJobs)
            .Where(x => x.CompletedAt.HasValue)
            .Select(x => x.CompletedAt.Value)
            .OrderByDescending(x => x)
            .FirstOrDefault(); //default datetime is DateTime.MinValue
        var lastCompletionTimeString = lastCompletionTime == DateTime.MinValue ? "Never" : lastCompletionTime.ToString("dd/MM/yyyy");

        var validationDatasetDisplay = new ValidationDatasetDisplay
        {
            ProductLayerId = inputValidationDataset.ProductLayerId,
            ValidationDatasetId = inputValidationDataset.ValidationDatasetId,
            ProductLayerDisplayName = inputValidationDataset.ProductLayer.FormattedProductLayerName,
            ProductLayerType = inputValidationDataset.ProductLayer.ProductLayerType,
            LastValidationCompleted = lastCompletionTimeString
        };

        if (populateStepCount)
        {
            validationDatasetDisplay.NumEnabledAutomaticValidationSteps = inputValidationDataset.ProductLayer.ProductLayerValidationStepConfigurations.Count(s => s.StepType == StepType.Automatic && s.IsEnabled);
            validationDatasetDisplay.NumEnabledManualValidationSteps = inputValidationDataset.ProductLayer.ProductLayerValidationStepConfigurations.Count(s => s.StepType == StepType.Manual && s.IsEnabled);
        }

        if (populateStartedValidationCount)
        {
            validationDatasetDisplay.NumStartedValidations = inputValidationDataset.ValidationJobs.Count(x => x.JobStatus == Status.Started);
        }

        if (populateActions)
        {
            validationDatasetDisplay.Actions = [ActionType.Edit, ActionType.History];

            if (!inputValidationDataset.ValidationJobs.Any())
            {
                validationDatasetDisplay.Actions.Add(ActionType.Delete);
            }
        }

        return validationDatasetDisplay;
    }
}
