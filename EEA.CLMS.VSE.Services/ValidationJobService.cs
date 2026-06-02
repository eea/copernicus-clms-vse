using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.ServiceData.Messaging;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Services.Services;

[ExcludeFromCodeCoverage]
public class ValidationJobService : IValidationJobService
{
    private readonly IFileService _fileService;
    private readonly IActivityService _activityService;
    private readonly IValidationJobRepository _validationJobRepository;
    private readonly IValidationModuleRepository _validationModuleRepository;
    private readonly IValidationStepRepository _validationStepRepository;
    private readonly IValidationDatasetRepository _validationDatasetRepository;
    private readonly IProductLayerValidationStepRepository _productLayerValidationStepRepository;
    private readonly IQueueProducer<VseJobQueueMessage> _queueProducer;
    private readonly IFileDownloaderService _fileDownloaderService;
    private readonly IUserService _userService;


    public ValidationJobService(IValidationJobRepository validationJobRepository,
                                IValidationStepRepository validationStepRepository,
                                IValidationDatasetRepository validationDatasetRepository,
                                IFileService fileService,
                                IActivityService activityService,
                                IProductLayerValidationStepRepository productLayerValidationStepRepository,
                                IQueueProducer<VseJobQueueMessage> queueProducer,
                                IFileDownloaderService fileDownloaderService,
                                IUserService userService,
                                IValidationModuleRepository validationModuleRepository)
    {
        _validationJobRepository = validationJobRepository;
        _validationStepRepository = validationStepRepository;
        _validationDatasetRepository = validationDatasetRepository;
        _fileService = fileService;
        _activityService = activityService;
        _productLayerValidationStepRepository = productLayerValidationStepRepository;
        _queueProducer = queueProducer;
        _fileDownloaderService = fileDownloaderService;
        _userService = userService;
        _validationModuleRepository = validationModuleRepository;
    }

    public async Task<PaginatedResult<JobDisplay>> GetPaginatedDisplayValidationJobs(int pageNumber, int pageSize, string sorting = "", bool sortAscending = false, List<(string Column, object? Value)>? filters = null)
    {
        if (pageNumber == 0)
        {
            throw new ArgumentException("pageNumber is not zero indexed, pageNumber must be greater than zero");
        }

        // return a paged result from the database. The DAL expects a zero indexed item, so we decrement the pageNumber here
        var productLayers = await _validationJobRepository.GetPageOfValidationJobs(pageNumber - 1, pageSize, sorting, sortAscending, filters);
        int totals = await _validationJobRepository.GetCountOfAllValidationJobs();

        var pagedResult = productLayers.Select(GetJobDisplayForValidationJob).ToList();

        return new PaginatedResult<JobDisplay>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    public async Task<PaginatedResult<JobDisplayForHomePage>> GetDisplayValidationJobsForCurrentUser(int pageNumber, int pageSize)
    {
        if (pageNumber == 0)
        {
            throw new ArgumentException("pageNumber is not zero indexed, pageNumber must be greater than zero");
        }
        var currentUserInfo = await _userService.GetCurrentUserInfo();
        string userId = currentUserInfo.Id;

        // return a paged result from the database. The DAL expects a zero indexed item, so we decrement the pageNumber here
        var validationJobs = await _validationJobRepository.GetPageOfValidationJobsForUser(userId, pageNumber - 1, pageSize);
        int totals = await _validationJobRepository.GetCountOfAllValidationJobsForUser(userId);

        var pagedResult = validationJobs.Select(GetJobDisplayForHomePageForValidationJob).ToList();

        return new PaginatedResult<JobDisplayForHomePage>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    public async Task<JobEditInfo> GetValidationJobEditInfo(int validationJobId)
    {
        var job = await _validationJobRepository.GetById(validationJobId, true);
        if (job == null)
        {
            throw new ArgumentException("Validation job not found.");
        }
        var validationJobEditInfo = new JobEditInfo();
        validationJobEditInfo.ProductLayerTypeDisplayName = job.ProductLayer.FormattedProductLayerName;
        validationJobEditInfo.ProductLayerDisplayName = job.ValidationDatasetVersion.Version;

        // We require the job status to know whether to make the job edit page read only if complete
        validationJobEditInfo.JobStatus = job.JobStatus;

        // Never display the phrase 'Latest'
        string formattedAlgorithmVersion = job.ValidationModule.CreatedOn.GetFormattedVersion(job.ValidationModule.Version);
        validationJobEditInfo.ValidationAlgorithmDisplayName = formattedAlgorithmVersion;

        // These files are optional so return empty lists if they don't exist
        if (job.ValidationJobFiles != null)
        {
            validationJobEditInfo.QcToolOutputJson = GetFileDisplayForFileType(job.ValidationJobFiles, FileType.QCToolOutput);
            validationJobEditInfo.UsabilityReport = GetFileDisplayForFileType(job.ValidationJobFiles, FileType.UsabilityReport);
            validationJobEditInfo.ValidationReport = GetFileDisplayForFileType(job.ValidationJobFiles, FileType.ValidationReport);

            validationJobEditInfo.SupportingDocumentation = new List<FileDisplay>();
            foreach (var supportingDocumentationFile in job.ValidationJobFiles.Where(x => x.File.FileType == FileType.SupportingDocumentation))
            {
                validationJobEditInfo.SupportingDocumentation.Add(_fileService.GetFileDisplayForFile(supportingDocumentationFile.File));
            }
        }

        validationJobEditInfo.BinBoundaries = job.BinBoundaries?.ToList();
        validationJobEditInfo.AggregatedCategories = string.IsNullOrWhiteSpace(job.AggregatedCategories) ? null : JsonSerializer.Deserialize<List<AggregatedCategoryInputModel>>(job.AggregatedCategories);
        validationJobEditInfo.IsFirstBinSeparate = job.IsFirstBinSeparate;


        return validationJobEditInfo;
    }

    public async Task<List<JobStepDisplay>> GetValidationJobStepInfo(int validationJobId)
    {
        var validationSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(validationJobId);
        return validationSteps.Select(GetJobStepDisplayForValidationStep).ToList();
    }


    public async Task<int> CreateValidationJob(JobInputModel inputModel)
    {
        var dataset = await _validationDatasetRepository.GetByProductLayerId(inputModel.ProductLayerId, true);
        var validationJob = new ValidationJob();
        validationJob.ProductLayerId = inputModel.ProductLayerId;
        validationJob.ValidationDatasetId = dataset.ValidationDatasetId;
        validationJob.ValidationDatasetVersionId = inputModel.ValidationDatasetVersionId;
        validationJob.ValidationModuleId = inputModel.ValidationDatasetAlgorithmId;
        validationJob.JobStatus = Status.Started;
        validationJob.CreatedAt = DateTime.UtcNow;
        validationJob.BinBoundaries = inputModel.BinBoundaries?.Any() == true ? inputModel.BinBoundaries.ToArray() : null;
        validationJob.IsFirstBinSeparate = inputModel.IsFirstBinSeparate;
        validationJob.AggregatedCategories = inputModel.AggregatedCategories?.Any() == true ? JsonSerializer.Serialize(inputModel.AggregatedCategories) : null;

        var currentUserInfo = await _userService.GetCurrentUserInfo();
        string userId = currentUserInfo.Id;
        validationJob.CreatedBy = userId;

        var createdValidationJob = await _validationJobRepository.Create(validationJob);

        await _activityService.CreateActivityForValidationJob(ActivityType.JobCreated, createdValidationJob.ValidationJobId);

        // Supporting documentation is optional
        if (inputModel.SupportingDocumentationFileIds != null && inputModel.SupportingDocumentationFileIds.Any(x => x != 0))
        {
            await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(createdValidationJob.ValidationJobId, inputModel.SupportingDocumentationFileIds);
            foreach (int fileId in inputModel.SupportingDocumentationFileIds)
            {
                await _activityService.CreateActivityForValidationJob(ActivityType.UploadFile, createdValidationJob.ValidationJobId, fileId);
            }
        }

        // QC Tool output is optional
        if (inputModel.QcToolOutputFileId.HasValue && inputModel.QcToolOutputFileId.Value != 0)
        {
            await _validationJobRepository.UpsertFileForJob(createdValidationJob.ValidationJobId, inputModel.QcToolOutputFileId, FileType.QCToolOutput);
            await _activityService.CreateActivityForValidationJob(ActivityType.UploadFile, createdValidationJob.ValidationJobId, inputModel.QcToolOutputFileId);
        }

        //Insert job steps, fire off to worker queue
        var productLayerSteps = await _productLayerValidationStepRepository.GetProductLayerValidationStepConfigurationsByProductLayerId(inputModel.ProductLayerId);
        var validationSteps = productLayerSteps
            .Where(x => x.IsEnabled)
            .Select(x => CreateValidationStepForProductLayerValidationStepConfiguration(createdValidationJob.ValidationJobId, x))
            .ToArray();
        var validationModule = await _validationModuleRepository.GetValidationModuleById(createdValidationJob.ValidationModuleId);
        await _validationStepRepository.BulkInsertValidationSteps(validationSteps);
        var retrievedValidationSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(createdValidationJob.ValidationJobId);

        foreach (var step in retrievedValidationSteps.Where(x => !x.IsManual))
        {
            _queueProducer.PublishMessage(new VseJobQueueMessage(
                step.AutomaticTaskName,
                step.ValidationStepId,
                createdValidationJob.ValidationJobId,
                validationModule.Version,
                step.AutomaticTaskArguments == null ? new Dictionary<string, object>() : JsonSerializer.Deserialize<Dictionary<string, object>>(step.AutomaticTaskArguments)));
        }

        return createdValidationJob.ValidationJobId;
    }

    public async Task<bool> FinaliseValidationJob(int validationJobId)
    {
        await _validationJobRepository.UpdateValidationJobStatus(validationJobId, Status.Complete);
        await _activityService.CreateActivityForValidationJob(ActivityType.JobComplete, validationJobId);

        return true;
    }

    public async Task<bool> AbortValidationJob(int validationJobId)
    {
        // Check that job status is Starting before aborting the job
        var jobEditInfo = await GetValidationJobEditInfo(validationJobId);

        if (jobEditInfo.JobStatus != Status.Started)
        {
            throw new InvalidOperationException($"Unexpected job status when aborting a validation job: {jobEditInfo.JobStatus}");
        }

        await _validationJobRepository.UpdateValidationJobStatus(validationJobId, Status.Aborted);
        await _activityService.CreateActivityForValidationJob(ActivityType.JobAborted, validationJobId);

        return true;
    }

    public async Task<bool> ChangeStepStatus(int validationJobId, int validationStepId, bool complete)
    {
        await _validationStepRepository.UpdateValidationStepStatus(validationStepId, complete ? Status.Complete : Status.Pending);
        var activityType = complete ? ActivityType.JobStepComplete : ActivityType.JobStepIncomplete;
        await _activityService.CreateActivityForValidationStep(activityType, validationJobId, validationStepId);

        return true;
    }

    public async Task<bool> AddCommentToJobStep(int validationJobId, int validationStepId, string comment)
    {
        await _activityService.CreateActivityForValidationStep(ActivityType.CommentAdded, validationJobId, validationStepId, comment);
        return true;
    }

    public async Task AddFileToValidationJob(int validationJobId, int vseFileId, FileType fileType)
    {
        switch (fileType)
        {
            case FileType.SupportingDocumentation:
                var validationJob = await _validationJobRepository.GetById(validationJobId, true);
                var existingFileIds = validationJob.ValidationJobFiles
                    .Where(x => x.File.FileType == FileType.SupportingDocumentation)
                    .Select(x => x.VseFileId).ToList();
                existingFileIds.Add(vseFileId);
                await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(validationJobId, existingFileIds);
                await _activityService.CreateActivityForValidationJob(ActivityType.UploadFile, validationJobId, vseFileId);
                break;
            case FileType.UsabilityReport:
            case FileType.ValidationReport:
                await _validationJobRepository.UpsertFileForJob(validationJobId, vseFileId, fileType);
                await _activityService.CreateActivityForValidationJob(ActivityType.UploadFile, validationJobId, vseFileId);
                break;
            default:
                throw new InvalidOperationException($"File type {fileType} is not valid and can not be attached to a validation job.");
        }
    }

    public async Task RemoveFileFromValidationJob(int validationJobId, FileType fileType, int? vseFileId = null)
    {
        switch (fileType)
        {
            case FileType.SupportingDocumentation:
                var validationJob = await _validationJobRepository.GetById(validationJobId, true);
                var existingFileIds = validationJob.ValidationJobFiles
                    .Where(x => x.File.FileType == FileType.SupportingDocumentation)
                    .Select(x => x.VseFileId).ToList();
                if (existingFileIds.Contains(vseFileId.Value))
                {
                    existingFileIds.Remove(vseFileId.Value);
                    await _validationJobRepository.AddOrRemoveJobSupportingDocumentation(validationJobId, existingFileIds);
                }
                else
                {
                    throw new InvalidOperationException($"File {vseFileId} is not attached to job {validationJobId} and cannot be removed.");
                }
                break;
            case FileType.UsabilityReport:
            case FileType.ValidationReport:
                await _validationJobRepository.UpsertFileForJob(validationJobId, null, fileType);
                break;
            default:
                throw new InvalidOperationException($"File type {fileType} is not valid and can not be removed from a validation job.");
        }
    }

    public async Task<List<JobStepFileDisplay>> GetJobStepFiles(int validationJobStepId)
    {
        var step = await _validationStepRepository.GetValidationStepById(validationJobStepId);
        var jobStepFiles = new List<JobStepFileDisplay>();
        foreach (var file in step.ValidationStepFiles)
        {
            var fileDisplay = _fileService.GetFileDisplayForFile(file.File);
            var jobStepFileDisplay = new JobStepFileDisplay(fileDisplay);
            if (jobStepFileDisplay.FileType == FileType.OutputPng)
            {
                var fileData = await _fileDownloaderService.GetFileByFileId(jobStepFileDisplay.VseFileId);
                jobStepFileDisplay.Base64Image = fileData.ConvertToBase64String();
            }
            jobStepFiles.Add(jobStepFileDisplay);
        }
        return jobStepFiles;
    }

    internal JobDisplayForHomePage GetJobDisplayForHomePageForValidationJob(ValidationJob inputValidationJob)
    {
        var jobDisplay = new JobDisplayForHomePage
        {
            Job = (url: $"/editjob/{inputValidationJob.ValidationJobId}",
                text: $"#{inputValidationJob.ValidationJobId} {inputValidationJob.ProductLayer.FormattedProductLayerName} {inputValidationJob.CreatedAt.ToString("dd/MM/yyyy")}"),
            Status = inputValidationJob.JobStatus
        };
        return jobDisplay;
    }

    internal JobDisplay GetJobDisplayForValidationJob(ValidationJobDisplay inputValidationJob)
    {
        // Use the View action if the job is complete
        var jobStatus = inputValidationJob.JobStatus;
        List<ActionType> actions = [];

        if (jobStatus is Status.Complete or Status.Aborted)
        {
            actions = [ActionType.View];
        }
        else
        {
            actions = [ActionType.Edit];
        }

        var jobDisplay = new JobDisplay
        {
            Id = inputValidationJob.ValidationJobId,
            JobId = $"#{inputValidationJob.ValidationJobId}",
            ProductLayerType = inputValidationJob.FormattedProductLayerName,
            StartDate = inputValidationJob.CreatedAt,
            Status = jobStatus,
            Actions = actions
        };

        return jobDisplay;
    }

    internal JobStepDisplay GetJobStepDisplayForValidationStep(ValidationStep inputValidationStep)
    {
        // All job steps will have a Comment action unless the job is complete
        var validationJobStatus = inputValidationStep.ValidationJob.JobStatus;
        List<ActionType> actions = [];
        if (validationJobStatus != Status.Complete)
        {
            actions = [ActionType.Comment];
        }

        // If the step is an Automatic step that is Complete or Failed, add a 'View Results' and 'Download Results' action
        var stepStatus = inputValidationStep.Status;
        bool isManual = inputValidationStep.IsManual;
        if (!isManual && (stepStatus == Status.Complete || stepStatus == Status.Failed))
        {
            // But only display the buttons if there are results to show
            bool hasFiles = inputValidationStep.ValidationStepFiles?.Any() ?? false;

            if (hasFiles)
            {
                actions.Add(ActionType.ShowResults);
                actions.Add(ActionType.DownloadResults);
            }
        }

        // If the step is failed we want to give the option to display the reason for failure
        string errorMessage = "";
        if (stepStatus == Status.Failed)
        {
            actions.Add(ActionType.ShowError);
            var failedActivity = inputValidationStep.Activities.FirstOrDefault(a => a.ActivityType == ActivityType.JobStepFailed);
            errorMessage = failedActivity?.Comment ?? "Unknown error";
        }

        var jobStepDisplay = new JobStepDisplay
        {
            ValidationDatasetId = inputValidationStep.ValidationJobId,
            ValidationStepId = inputValidationStep.ValidationStepId,
            Step = inputValidationStep.Name,
            Type = inputValidationStep.IsManual ? StepType.Manual : StepType.Automatic,
            StepComplete = isManual && validationJobStatus != Status.Complete && validationJobStatus != Status.Aborted ? inputValidationStep.Status == Status.Complete : null,
            Status = stepStatus,
            ErrorMessage = errorMessage,
            Actions = actions
        };

        return jobStepDisplay;
    }

    internal ValidationStep CreateValidationStepForProductLayerValidationStepConfiguration(int jobId, ProductLayerValidationStepConfiguration inputStepConfiguration)
    {
        bool isManual = inputStepConfiguration.StepType == StepType.Manual;

        var validationStep = new ValidationStep
        {
            ValidationJobId = jobId,
            Name = inputStepConfiguration.ValidationStep,
            Description = inputStepConfiguration.ValidationStepDescription,
            IsManual = isManual,

            //UserId - We don't know how / when this is set yet
            Status = Status.Pending,
            FailJobOnError = inputStepConfiguration.FailJobOnError,
            AutomaticTaskArguments = inputStepConfiguration.AutomaticTaskArguments,
            AutomaticTaskName = inputStepConfiguration.AutomaticTaskName,
            StepOrder = inputStepConfiguration.StepOrder
        };

        return validationStep;
    }

    private FileDisplay? GetFileDisplayForFileType(IEnumerable<ValidationJobFile> files, FileType type)
    {
        var file = files.FirstOrDefault(x => x.File.FileType == type);
        if (file == null)
        {
            return null;
        }

        return _fileService.GetFileDisplayForFile(file.File);
    }
}
