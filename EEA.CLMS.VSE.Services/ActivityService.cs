using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.ActivityMessageServices;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Services;

public class ActivityService : IActivityService
{
    private readonly IActivityRepository _activityRepository;
    private readonly IActivityMessageServiceResolver _activityMessageServiceResolver;
    private readonly IUserService _userService;
    private readonly IFileService _fileService;

    public ActivityService(IActivityRepository activityRepository, 
        IActivityMessageServiceResolver activityMessageServiceResolver, 
        IUserService userService,
        IFileService fileService)
    {
        _activityRepository = activityRepository;
        _activityMessageServiceResolver = activityMessageServiceResolver;
        _userService = userService;
        _fileService = fileService;
    }

    public async Task<PaginatedResult<ActivityDisplay>> GetPaginatedActivities(int pageNumber, int pageSize)
    {
        if (pageNumber == 0)
        {
            throw new ArgumentException("pageNumber is not zero indexed, pageNumber must be greater than zero");
        }

        var activities = await _activityRepository.GetPageOfActivities(pageNumber - 1, pageSize);
        int totals = await _activityRepository.GetCountOfAllActivities();
        var pagedResult = new List<ActivityDisplay>();
        foreach (var activity in activities)
        {
            pagedResult.Add(await MapToViewModel(activity, true));
        }

        return new PaginatedResult<ActivityDisplay>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    public async Task<PaginatedResult<ActivityDisplay>> GetPaginatedActivitiesForValidationDataset(int validationDatasetId, int pageNumber, int pageSize)
    {
        if (pageNumber == 0)
        {
            throw new ArgumentException("pageNumber is not zero indexed, pageNumber must be greater than zero");
        }

        var activities = await _activityRepository.GetPageOfActivitiesForValidationDataset(validationDatasetId, pageNumber - 1, pageSize);
        int totals = await _activityRepository.GetCountOfAllActivitiesForValidationDataset(validationDatasetId);
        var pagedResult = new List<ActivityDisplay>();
        foreach (var activity in activities)
        {
            pagedResult.Add(await MapToViewModel(activity, false));
        }

        return new PaginatedResult<ActivityDisplay>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    public async Task<PaginatedResult<ActivityDisplay>> GetPaginatedActivitiesForValidationJob(int validationJobId, int pageNumber, int pageSize)
    {
        if (pageNumber == 0)
        {
            throw new ArgumentException("pageNumber is not zero indexed, pageNumber must be greater than zero");
        }

        var activities = await _activityRepository.GetPageOfActivitiesForValidationJob(validationJobId, pageNumber - 1, pageSize);
        int totals = await _activityRepository.GetCountOfAllActivitiesForValidationJob(validationJobId);
        var pagedResult = new List<ActivityDisplay>();
        foreach (var activity in activities)
        {
            pagedResult.Add(await MapToViewModel(activity, false));
        }

        return new PaginatedResult<ActivityDisplay>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    public async Task<ActivityDisplay> CreateActivityForProductLayer(ActivityType activityType, int productLayerId, int productLayerValidationStepConfigurationId)
    {
        var currentUserInfo = await _userService.GetCurrentUserInfo();
        var activity = new Activity();
        activity.ActivityType = activityType;
        activity.ProductLayerId = productLayerId;
        activity.ProductLayerValidationStepConfigurationId = productLayerValidationStepConfigurationId;
        activity.UserId = currentUserInfo.Id;
        activity.CreatedAt = DateTime.UtcNow;

        activity = await _activityRepository.Create(activity);
        return await MapToViewModel(activity);
    }
    public async Task<ActivityDisplay> CreateActivityForValidationDataset(ActivityType activityType, int validationDatasetId, int? validationDatasetVersionId = null, int? fileId = null, string? comment = null)
    {
        var currentUserInfo = await _userService.GetCurrentUserInfo();
        var activity = new Activity();
        activity.ActivityType = activityType;
        activity.ValidationDatasetId = validationDatasetId;
        activity.ValidationDatasetVersionId = validationDatasetVersionId;
        activity.VseFileId = fileId;
        activity.UserId = currentUserInfo.Id;
        activity.CreatedAt = DateTime.UtcNow;
        if (comment != null)
        {
            activity.Comment = comment;
        }

        activity = await _activityRepository.Create(activity);
        return await MapToViewModel(activity);
    }

    public async Task<ActivityDisplay> CreateActivityForValidationJob(ActivityType activityType, int validationJobId, int? fileId = null)
    {
        var currentUserInfo = await _userService.GetCurrentUserInfo();
        var activity = new Activity();
        activity.ActivityType = activityType;
        activity.ValidationJobId = validationJobId;
        activity.VseFileId = fileId;
        activity.UserId = currentUserInfo.Id;
        activity.CreatedAt = DateTime.UtcNow;

        activity = await _activityRepository.Create(activity);
        return await MapToViewModel(activity);
    }

    public async Task<ActivityDisplay> CreateActivityForValidationStep(ActivityType activityType, int validationJobId, int validationStepId, string? comment = null)
    {
        var currentUserInfo = await _userService.GetCurrentUserInfo();
        var activity = new Activity();
        activity.ActivityType = activityType;
        activity.ValidationStepId = validationStepId;
        activity.ValidationJobId = validationJobId;
        activity.UserId = currentUserInfo.Id;
        activity.CreatedAt = DateTime.UtcNow;
        if (comment != null)
        {
            activity.Comment = comment;
        }

        activity = await _activityRepository.Create(activity);
        return await MapToViewModel(activity);
    }

    public async Task<FileDisplay> GetFileDisplayForActivity(int activityId)
    {
        var activity = await _activityRepository.GetById(activityId, true);
        return _fileService.GetFileDisplayForFile(activity.VseFile);
    }

    /// <summary>
    /// Creates an ActivityDisplay from a passed Activity.
    /// </summary>
    /// <param name="model"></param>
    /// <param name="forHomepage">Hyperlinks are only needed for the homepage view, to link to the respective product layer / dataset / job</param>
    /// <returns></returns>
    internal async Task<ActivityDisplay> MapToViewModel(Activity model, bool forHomepage = false)
    {
        if (model == null) return null;
        var viewModel = new ActivityDisplay();
        viewModel.Id = model.ActivityId;
        viewModel.CreatedAt = model.CreatedAt;
        viewModel.DisplayCreatedAt = model.CreatedAt.ToDaysAgo(DateTime.UtcNow);
        viewModel.DisplayActivityText = await GetActivityTextForActivity(model, forHomepage);
        if (forHomepage)
        {
            if (model.ProductLayerId.HasValue)
            {
                viewModel.DisplayActivityTextWithHyperlink = ($"/editproductlayer/{model.ProductLayerId}", viewModel.DisplayActivityText);
            }
            else if (model.ValidationDatasetId.HasValue)
            {
                viewModel.DisplayActivityTextWithHyperlink = ($"/editvalidationdataset/{model.ValidationDatasetId}", viewModel.DisplayActivityText);
            }
            else if (model.ValidationJobId.HasValue)
            {
                viewModel.DisplayActivityTextWithHyperlink = ($"/editjob/{model.ValidationJobId}", viewModel.DisplayActivityText);
            }
            else if (model.ValidationStepId.HasValue)
            {
                viewModel.DisplayActivityTextWithHyperlink = ($"/editjob/{model.ValidationStep.ValidationJobId}", viewModel.DisplayActivityText);
            }
        }
        if (model.VseFileId.HasValue)
        {
            viewModel.Actions.Add(ActionType.Download);
        }

        return viewModel;
    }

    internal async Task<string> GetActivityTextForActivity(Activity activity, bool forHomepage)
    {
        var messageService = _activityMessageServiceResolver.GetActivityMessageServiceProvider(activity.ActivityType);
        return forHomepage ?
            await messageService.GetActivityMessageForHomepage(activity) :
            await messageService.GetActivityMessageForSpecificPage(activity);
    }
}
