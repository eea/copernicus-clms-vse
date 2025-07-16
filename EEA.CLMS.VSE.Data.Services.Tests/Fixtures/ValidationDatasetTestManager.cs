using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
public class ValidationDatasetTestManager
{
    private readonly VseFileRepository _vseFileRepository;
    public ApplicationUserTestManager _applicationUserTestManager;
    private readonly ActivityRepository _activityRepository;

    public ValidationDatasetTestManager(DatabaseFixture fixture)
    {
        _vseFileRepository = new VseFileRepository(fixture.ApplicationDbContext);
        _applicationUserTestManager = new ApplicationUserTestManager(fixture);
        _activityRepository = new ActivityRepository(fixture.ApplicationDbContext);
    }

    /// <summary>
    /// Creates a new activity associated with a validation dataset or version.
    /// </summary>
    /// <returns>The created activity.</returns>
    public async Task<Activity> CreateActivity(int validationDatasetId, int? validationDatasetVersionId = null)
    {
        var activity = new Activity
        {
            ValidationDatasetId = validationDatasetId,
            ValidationDatasetVersionId = validationDatasetVersionId,
            CreatedAt = DateTime.UtcNow,
            Comment = "Test activity",
            ActivityType = ActivityType.ValidationDatasetCreated
        };

        return await _activityRepository.Create(activity);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new file.
    /// </summary>
    /// <returns>The created file.</returns>
    public async Task<VSEFile> CreateFile(FileType fileType)
    {
        // Create a user to associate with the file
        var uploadDate = DateTimeOffset.UtcNow;
        var lockoutDate = DateTimeOffset.UtcNow;
        var uniqueIdForUser = Guid.NewGuid();
        var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

        var file = new VSEFile
        {
            DisplayName = "TestFile",
            InternalFilename = "TestFile.gpkg",
            UserId = user.Id,
            UploadedAt = DateTime.UtcNow,
            FileType = fileType
        };

        return await _vseFileRepository.Create(file);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new ValidationDataset.
    /// </summary>
    /// <returns>The created ValidationDataset.</returns>
    public ValidationDataset CreateValidationDatasetPoco(int productLayerId)
    {
        var validationDataset = new ValidationDataset
        {
            ProductLayerId = productLayerId
        };

        return validationDataset;
    }

    public ValidationDatasetVersion CreateValidationDatasetVersionPoco(int validationDatasetId)
    {
        var validationDatasetVersion = new ValidationDatasetVersion
        {
            ValidationDatasetId = validationDatasetId,
            CreatedAt = DateTime.UtcNow,
            ValueColumn = "ExampleValueColumn",
            Version = "ExampleVersion"
        };

        return validationDatasetVersion;
    }

    public ValidationJob CreateValidationJobPoco(int productLayerId, int validationDatasetId, int validationDatasetVersionId, int validationModuleId)
    {
        var validationJob = new ValidationJob
        {
            ProductLayerId = productLayerId,
            ValidationDatasetId = validationDatasetId,
            ValidationDatasetVersionId = validationDatasetVersionId,
            ValidationModuleId = validationModuleId,
            CreatedAt = DateTime.UtcNow,
            JobStatus = Status.Started
        };

        return validationJob;
    }

    public ValidationStep CreateValidationStepPoco(int datasetJobId)
    {
        var validationStep = new ValidationStep
        {
            ValidationJobId = datasetJobId,
            Name = "Test Step",
            IsManual = false,
            Status = Status.Started,
            AutomaticTaskArguments = Guid.NewGuid().ToString(),
            FailJobOnError = false
        };

        return validationStep;
    }

    public ValidationModule CreateValidationModulePoco(int version)
    {
        var validationModule = new ValidationModule
        {
            Version = version,
            Hash = Guid.NewGuid().ToString(),
            CreatedOn = DateTime.UtcNow
        };

        return validationModule;
    }
}
