using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.ActivityMessageServices;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class ActivityServiceTests
{
    private readonly IFixture _fixture;
    private readonly IActivityRepository _activityRepository;
    private readonly IActivityMessageServiceResolver _activityMessageServiceResolver;
    private readonly IFileService _fileService;
    private ActivityService _activityService;

    public ActivityServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _fixture.Customize(new NoCircularReferencesCustomization());
        _activityRepository = _fixture.Freeze<IActivityRepository>();
        _activityMessageServiceResolver = _fixture.Freeze<IActivityMessageServiceResolver>();
        _fileService = _fixture.Freeze<IFileService>();
        SetupActivityMessageService("Test activity message");
        _activityService = _fixture.Create<ActivityService>();
    }

    private void SetupActivityMessageService(string activityMessage)
    {
        var activityMessageService = Substitute.For<IActivityMessageService>();

        _activityMessageServiceResolver
            .GetActivityMessageServiceProvider(Arg.Any<ActivityType>())
            .Returns(activityMessageService);

        activityMessageService
            .GetActivityMessageForSpecificPage(Arg.Any<Activity>())
            .Returns(activityMessage);

        activityMessageService
            .GetActivityMessageForHomepage(Arg.Any<Activity>())
            .Returns(activityMessage);
    }

    public class GetDisplayActivities : ActivityServiceTests
    {
        List<Activity> _staticActivities;
        List<Activity> _staticActivitiesForJob;
        List<Activity> _staticActivitiesForDataset;
        public GetDisplayActivities()
        {
            _staticActivities = new List<Activity>
            {
                new() { ActivityId = 1, ActivityType = ActivityType.ObjectCreated, ValidationDatasetId = 1, ProductLayerId = 1, ProductLayerValidationStepConfigurationId = 1 },
                new() { ActivityId = 2, ActivityType = ActivityType.ObjectCreated, ValidationDatasetId = 1 },
                new() { ActivityId = 3, ActivityType = ActivityType.ObjectCreated, ValidationJobId = 1 },
            };
            _activityRepository.GetPageOfActivities(0, 10).Returns(_staticActivities);

            _staticActivitiesForDataset = new List<Activity>
            {
                new() { ActivityId = 1, ActivityType = ActivityType.ObjectCreated, ValidationDatasetId = 1, ProductLayerId = 1, ProductLayerValidationStepConfigurationId = 1 },
                new() { ActivityId = 2, ActivityType = ActivityType.ObjectCreated, ValidationDatasetId = 1 },
            };
            _activityRepository.GetPageOfActivitiesForValidationDataset(1, 0, 10).Returns(_staticActivitiesForDataset);
            _staticActivitiesForDataset = new List<Activity>
            {
                new() { ActivityId = 3, ActivityType = ActivityType.ObjectCreated, ValidationJobId = 1 },
            };
            _activityRepository.GetPageOfActivitiesForValidationJob(1, 0, 10).Returns(_staticActivitiesForDataset);
        }

        [Fact]
        public async Task GetAllReturnsAllData()
        {
            // Act
            var result = await _activityService.GetPaginatedActivities(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(_staticActivities.Count(), result.Items.Count);
        }

        [Fact]
        public async Task GetDisplayActivitiesForValidationDatasetReturnsReducedSet()
        {
            // Act
            var result = await _activityService.GetPaginatedActivitiesForValidationDataset(1, 1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(_staticActivities.Where(x => x.ValidationDatasetId != null).Count(), result.Items.Count);
        }

        [Fact]
        public async Task GetDisplayActivitiesForValidationJobReturnsReducedSet()
        {
            // Act
            var result = await _activityService.GetPaginatedActivitiesForValidationJob(1, 1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(_staticActivities.Where(x => x.ValidationJobId != null).Count(), result.Items.Count);
        }
    }

    public class CreateNewActivity : ActivityServiceTests
    {
        [Fact]
        [Description("Ensures that a new activity is created and associated with a dataset")]
        public async Task CreateActivityForValidationDatasetReturnsNewDisplayActivity()
        {
            // Arrange
            var createdActivity = new Activity
            {
                ActivityId = 1,
                ActivityType = ActivityType.CommentAdded,
                ValidationDatasetId = 1,
                ValidationDatasetVersionId = 2,
                Comment = "Test comment",
                CreatedAt = DateTime.UtcNow
            };
            _activityRepository.Create(Arg.Any<Activity>()).Returns(createdActivity);

            // Act
            ActivityDisplay result = await _activityService.CreateActivityForValidationDataset(ActivityType.CommentAdded, 1, 2);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Test activity message", result.DisplayActivityText);
            Assert.False(string.IsNullOrWhiteSpace(result.DisplayCreatedAt));
        }

        [Fact]
        [Description("Ensures that a new activity is created and associated with a dataset")]
        public async Task CreateActivityForProductLayerReturnsNewDisplayActivity()
        {
            // Arrange
            var createdActivity = new Activity
            {
                ActivityId = 1,
                ActivityType = ActivityType.CommentAdded,
                ProductLayerId = 1,
                ProductLayerValidationStepConfigurationId = 1,
                Comment = "Test comment",
                CreatedAt = DateTime.UtcNow
            };
            _activityRepository.Create(Arg.Any<Activity>()).Returns(createdActivity);

            // Act
            ActivityDisplay result = await _activityService.CreateActivityForProductLayer(ActivityType.CommentAdded, 1, 1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Test activity message", result.DisplayActivityText);
            Assert.False(string.IsNullOrWhiteSpace(result.DisplayCreatedAt));
        }

        [Fact]
        [Description("Ensures that a new activity is created and associated with a job")]
        public async Task CreateActivityForValidationJob()
        {
            // Arrange
            var createdActivity = new Activity
            {
                ActivityId = 1,
                ActivityType = ActivityType.CommentAdded,
                ValidationJobId = 1,
                Comment = "Test comment",
                CreatedAt = DateTime.UtcNow
            };
            _activityRepository.Create(Arg.Any<Activity>()).Returns(createdActivity);

            // Act
            ActivityDisplay result = await _activityService.CreateActivityForValidationJob(ActivityType.CommentAdded, 1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Test activity message", result.DisplayActivityText);
            Assert.False(string.IsNullOrWhiteSpace(result.DisplayCreatedAt));
        }

        [Fact]
        [Description("Ensures that a new activity is created and associated with a dataset, and has an associated file")]
        public async Task CreateActivityForValidationDataset()
        {// Arrange
            var createdActivity = new Activity
            {
                ActivityId = 1,
                ActivityType = ActivityType.CommentAdded,
                ValidationDatasetId = 1,
                ValidationDatasetVersionId = 2,
                VseFileId = 123,
                Comment = "Test comment",
                CreatedAt = DateTime.UtcNow
            };
            _activityRepository.Create(Arg.Any<Activity>()).Returns(createdActivity);

            // Act
            ActivityDisplay result = await _activityService.CreateActivityForValidationDataset(ActivityType.CommentAdded, 1, 2, 123);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Test activity message", result.DisplayActivityText);
            Assert.False(string.IsNullOrWhiteSpace(result.DisplayCreatedAt));
        }

        [Fact]
        [Description("Ensures that a new activity is created and associated with a job, and has an associated file")]
        public async Task CreateActivityForValidationJobWithFile()
        {// Arrange
            var createdActivity = new Activity
            {
                ActivityId = 1,
                ActivityType = ActivityType.CommentAdded,
                ValidationJobId = 1,
                VseFileId = 123,
                Comment = "Test comment",
                CreatedAt = DateTime.UtcNow
            };
            _activityRepository.Create(Arg.Any<Activity>()).Returns(createdActivity);

            // Act
            ActivityDisplay result = await _activityService.CreateActivityForValidationJob(ActivityType.CommentAdded, 1, 123);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Test activity message", result.DisplayActivityText);
            Assert.False(string.IsNullOrWhiteSpace(result.DisplayCreatedAt));
        }

        [Fact]
        [Description("Ensures that a new activity is created and associated with a job step")]
        public async Task CreateActivityForValidationStepWithFile()
        {// Arrange
            var createdActivity = new Activity
            {
                ActivityId = 1,
                ActivityType = ActivityType.CommentAdded,
                ValidationStepId = 1,
                Comment = "Test comment",
                CreatedAt = DateTime.UtcNow
            };
            _activityRepository.Create(Arg.Any<Activity>()).Returns(createdActivity);

            // Act
            ActivityDisplay result = await _activityService.CreateActivityForValidationStep(ActivityType.CommentAdded, 1, 1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Test activity message", result.DisplayActivityText);
            Assert.False(string.IsNullOrWhiteSpace(result.DisplayCreatedAt));
        }


        [Fact]
        public async Task GetFileDisplayForActivity()
        {
            // Arrange
            var vseFile = _fixture.Create<VSEFile>();
            var createdActivity = _fixture.Create<Activity>();
            createdActivity.VseFileId = vseFile.VseFileId;
            createdActivity.VseFile = vseFile;
            _activityRepository.GetById(createdActivity.ActivityId, true).Returns(createdActivity);
            var fileDisplay = _fixture.Create<FileDisplay>();
            _fileService.GetFileDisplayForFile(vseFile).Returns(fileDisplay);
            
            // Act
            var result = await _activityService.GetFileDisplayForActivity(createdActivity.ActivityId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(fileDisplay, result);
        }
    }

    public class ActivityMapToViewModel : ActivityServiceTests
    {
        [Fact]
        public async void MapToViewModelReturnsNewDisplayActivity()
        {
            //Arrange
            var activity = new Activity();
            activity.ActivityId = 1;
            activity.ActivityType = ActivityType.CommentAdded;
            activity.CreatedAt = DateTime.UtcNow;
            activity.UserId = "123";

            //Act
            var result = await _activityService.MapToViewModel(activity);

            //Assert
            Assert.Equal(activity.ActivityId, result.Id);
            Assert.Equal(activity.CreatedAt, result.CreatedAt);
        }
    }
}
