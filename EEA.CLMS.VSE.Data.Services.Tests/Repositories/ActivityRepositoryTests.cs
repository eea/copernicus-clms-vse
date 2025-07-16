using System.ComponentModel;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ActivityRepositoryTests
{
    private readonly ActivityRepository _activityRepository;
    private readonly ActivityTestManager _activityTestManager;


    private readonly ValidationJobRepository _validationJobRepository;
    private readonly VseFileRepository _vseFileRepository;
    private readonly ValidationDatasetTestManager _testManager;
    private readonly ApplicationUserTestManager _applicationUserTestManager;
    private readonly ProductLayer _testProductLayer;
    private readonly ValidationModule _testValidationModule;
    private readonly ValidationDataset _testValidationDataset;
    private readonly ValidationDatasetVersion _testValidationDatasetVersion;
    private readonly ValidationJob _testValidationJob;

    private ActivityRepositoryTests(DatabaseFixture fixture)
    {
        _activityRepository = new ActivityRepository(fixture.ApplicationDbContext);
        _activityTestManager = new ActivityTestManager();


        _validationJobRepository = new ValidationJobRepository(fixture.ApplicationDbContext);
        _vseFileRepository = new VseFileRepository(fixture.ApplicationDbContext);
        _testManager = new ValidationDatasetTestManager(fixture);
        _applicationUserTestManager = _testManager._applicationUserTestManager;

        //Create a reusable product layer, dataset and version For all datasets to connect to
        var boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        var productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        var validationDatasetRepository = new ValidationDatasetRepository(fixture.ApplicationDbContext);
        var validationModuleRepository = new ValidationModuleRepository(fixture.ApplicationDbContext);
        var productLayerTestManager = new ProductLayerBoundaryTestManager(fixture);
        var testBoundaryFile = productLayerTestManager.CreateFile().Result;
        var testBoundary = productLayerTestManager.CreateBoundaryPoco(testBoundaryFile.VseFileId);
        var createdTestBoundary = boundaryRepository.Create(testBoundary).Result;
        var testProductLayer = productLayerTestManager.CreateProductLayerPoco(createdTestBoundary.BoundaryId);
        _testProductLayer = productLayerRepository.Create(testProductLayer).Result;
        var validationDataset = _testManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
        var validationDatasetId = validationDatasetRepository.Create(validationDataset).Result;
        _testValidationDataset = validationDatasetRepository.GetById(validationDatasetId, true).Result;
        var validationDatasetVersion = _testManager.CreateValidationDatasetVersionPoco(validationDatasetId);
        var blindValidationFile = _testManager.CreateFile(FileType.BlindValidation).Result;
        validationDatasetVersion.BlindValidationFileId = blindValidationFile.VseFileId;
        _testValidationDatasetVersion = validationDatasetRepository.CreateValidationDatasetVersion(validationDatasetVersion).Result;
        var validationDatasetModule = _testManager.CreateValidationModulePoco(validationModuleRepository.GetAll().Result.Count + 1);
        _testValidationModule = validationModuleRepository.Create(validationDatasetModule).Result;
        var validationJob = _testManager.CreateValidationJobPoco(_testProductLayer.ProductLayerId, _testValidationDataset.ValidationDatasetId, _testValidationDatasetVersion.ValidationDatasetVersionId, _testValidationModule.ValidationModuleId);
        _testValidationJob = _validationJobRepository.Create(validationJob).Result;
    }

    public class CreateActivityTests(DatabaseFixture fixture) : ActivityRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that an activity is successfully created in the repository")]
        public async Task Success()
        {
            // arrange
            var activity = _activityTestManager.CreateActivityPoco();

            // act
            var createdActivity = await _activityRepository.Create(activity);

            // assert
            Assert.NotNull(createdActivity);
            Assert.Equal(activity.ActivityType, createdActivity.ActivityType);
        }
    }

    public class GetActivityByIdTests(DatabaseFixture fixture) : ActivityRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that an activity is successfully retrieved by ID")]
        public async Task Success()
        {
            // arrange
            var activity = _activityTestManager.CreateActivityPoco();
            var createdActivity = await _activityRepository.Create(activity);

            // act
            var retrievedActivity = await _activityRepository.GetById(createdActivity.ActivityId, false);

            // assert
            Assert.NotNull(retrievedActivity);
            Assert.Equal(createdActivity.ActivityId, retrievedActivity.ActivityId);
        }

        [Fact]
        [Description("Ensures that an exception is thrown for a non-existing activity ID when throwOnNotFound is true")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _activityRepository.GetById(nonExistentId, true));
        }
    }

    public class GetAllActivitiesTests(DatabaseFixture fixture) : ActivityRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that all activities are successfully retrieved")]
        public async Task Success()
        {
            // arrange
            var activity1 = _activityTestManager.CreateActivityPoco();
            activity1 = await _activityRepository.Create(activity1);
            var activity2 = _activityTestManager.CreateActivityPoco();
            activity2 = await _activityRepository.Create(activity2);

            // act
            var retrievedActivities = await _activityRepository.GetPageOfActivities(0, 10);

            // assert
            Assert.NotNull(retrievedActivities);
            Assert.Contains(activity1, retrievedActivities);
            Assert.Contains(activity2, retrievedActivities);
            Assert.True(retrievedActivities.Count() >= 2);
        }
    }

    public class GetPageOfActivities(DatabaseFixture fixture) : ActivityRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures we are able to properly page though a large dataset")]
        public async Task EnsurePaginationIsAccurate()
        {
            // arrange

            // delete existing data
            var existingRecords = await _activityRepository.GetPageOfActivities(0, int.MaxValue);

            // create 1950 items, to ensure 20 pages, with the last being 50 items
            for (int i = 0; i < 1950 - existingRecords.Count; i++)
            {
                var activity = _activityTestManager.CreateActivityPoco();
                await _activityRepository.Create(activity);
            }

            // act & assert
            for (int i = 0; i < 21; i++)
            {
                var results = await _activityRepository.GetPageOfActivities(i, 100);
                if (i < 19)
                {
                    Assert.Equal(100, results.Count);
                }
                else if (i == 19)
                {
                    // the last page should have 50 records
                    Assert.Equal(50, results.Count);
                }
                else
                {
                    // if we ask for a page beyond what we have, return no results
                    Assert.Empty(results);
                }
            }
            var totalRecords = await _activityRepository.GetCountOfAllActivities();
            Assert.Equal(1950, totalRecords);
        }

        [Fact]
        [Description("Ensures we are able to properly page though a large dataset")]
        public async Task EnsurePaginationForDatasetIsAccurate()
        {
            // arrange

            // delete existing data
            var existingRecords = await _activityRepository.GetPageOfActivitiesForValidationDataset(_testValidationDataset.ValidationDatasetId, 0, int.MaxValue);

            // create 450 items, to ensure 5 pages, with the last being 50 items
            for (int i = 0; i < 450 - existingRecords.Count; i++)
            {
                var activity = _activityTestManager.CreateActivityPoco();
                activity.ValidationDatasetId = _testValidationDataset.ValidationDatasetId;
                await _activityRepository.Create(activity);
            }

            // act & assert
            for (int i = 0; i < 6; i++)
            {
                var results = await _activityRepository.GetPageOfActivitiesForValidationDataset(_testValidationDataset.ValidationDatasetId, i, 100);
                if (i < 4)
                {
                    Assert.Equal(100, results.Count);
                }
                else if (i == 4)
                {
                    // the last page should have 50 records
                    Assert.Equal(50, results.Count);
                }
                else
                {
                    // if we ask for a page beyond what we have, return no results
                    Assert.Empty(results);
                }
            }
            var totalRecords = await _activityRepository.GetCountOfAllActivitiesForValidationDataset(_testValidationDataset.ValidationDatasetId);
            Assert.Equal(450, totalRecords);
        }

        [Fact]
        [Description("Ensures we are able to properly page though a large dataset")]
        public async Task EnsurePaginationForJobIsAccurate()
        {
            // arrange

            // delete existing data
            var existingRecords = await _activityRepository.GetPageOfActivitiesForValidationJob(_testValidationJob.ValidationJobId, 0, int.MaxValue);

            // create 450 items, to ensure 5 pages, with the last being 50 items
            for (int i = 0; i < 450 - existingRecords.Count; i++)
            {
                var activity = _activityTestManager.CreateActivityPoco();
                activity.ValidationJobId = _testValidationJob.ValidationJobId;
                await _activityRepository.Create(activity);
            }

            // act & assert
            for (int i = 0; i < 6; i++)
            {
                var results = await _activityRepository.GetPageOfActivitiesForValidationJob(_testValidationJob.ValidationJobId, i, 100);
                if (i < 4)
                {
                    Assert.Equal(100, results.Count);
                }
                else if (i == 4)
                {
                    // the last page should have 50 records
                    Assert.Equal(50, results.Count);
                }
                else
                {
                    // if we ask for a page beyond what we have, return no results
                    Assert.Empty(results);
                }
            }
            var totalRecords = await _activityRepository.GetCountOfAllActivitiesForValidationJob(_testValidationJob.ValidationJobId);
            Assert.Equal(450, totalRecords);
        }
    }
}
