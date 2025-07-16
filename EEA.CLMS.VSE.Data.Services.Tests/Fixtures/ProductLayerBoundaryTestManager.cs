using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

public class ProductLayerBoundaryTestManager
{
    private readonly BoundaryRepository _boundaryRepository;
    private readonly VseFileRepository _vseFileRepository;
    private readonly ApplicationUserTestManager _applicationUserTestManager;
    private readonly ApplicationDbContext _dbContext;

    public ProductLayerBoundaryTestManager(DatabaseFixture fixture)
    {
        _dbContext = fixture.ApplicationDbContext;
        _boundaryRepository = new BoundaryRepository(_dbContext);
        _vseFileRepository = new VseFileRepository(_dbContext);
        _applicationUserTestManager = new ApplicationUserTestManager(fixture);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new file.
    /// </summary>
    /// <returns>The created file.</returns>
    public async Task<VSEFile> CreateFile()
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
            FileType = FileType.Boundary
        };

        return await _vseFileRepository.Create(file);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new product layer.
    /// </summary>
    /// <param name="boundaryId">The ID of the boundary to associate with the product layer.</param>
    /// <returns>The created product layer.</returns>
    public ProductLayer CreateProductLayerPoco(int boundaryId)
    {
        var productLayer = new ProductLayer
        {
            ProductLayerName = "Test Product Layer",
            ProductLayerType = ProductLayerType.CategoricalRaster,
            Years = "2015 to 2023",
            IsUsingInternalVseService = true,
            ProductLayerDatasetPath = "SampleDatasetPath",
            BoundaryId = boundaryId,
            ProductLayerVersionAndRevision = "ExampleVersionAndRevision",
            AssociatedProduct = "Test Associated Product",
            AssociatedProductSuite = "Test Associated Product Suite",
            IsProductLayerDataCompressed = true,
            EstimatorMethod = EstimatorMethod.RatioEstimatorWithIndicatorFunction
        };

        return productLayer;
    }

    /// <summary>
    /// Creates and adds product layer validation step configurations to a product layer.
    /// </summary>
    /// <returns>The created step configuration.</returns>
    public async Task<ProductLayerValidationStepConfiguration> AddProductLayerValidationStepConfiguration(int productLayerId)
    {
        var productLayerStepConfig = new ProductLayerValidationStepConfiguration
        {
            ProductLayerId = productLayerId,
            ValidationStep = "Test Validation Step",
            ValidationStepDescription = "Example description",
            StepType = StepType.Automatic,
            IsEnabled = true,
            FailJobOnError = false,
            StepOrder = 1,
            AutomaticTaskName = "TaskName",
            AutomaticTaskArguments = "TaskArgs",
            PreventDisable = false
        };

        await _dbContext.ProductLayerValidationStepConfigurations.AddAsync(productLayerStepConfig);
        await _dbContext.SaveChangesAsync();

        return productLayerStepConfig;
    }

    /// <summary>
    /// Creates and adds an activity associated with a product layer.
    /// </summary>
    /// <returns>The created activity.</returns>
    public async Task<Activity> AddActivityForProductLayer(int productLayerId)
    {
        var productLayerActivity = new Activity
        {
            ProductLayerId = productLayerId,
            CreatedAt = DateTime.UtcNow,
            Comment = "Test Activity for Product Layer",
            ActivityType = ActivityType.CommentAdded
        };

        await _dbContext.Activities.AddAsync(productLayerActivity);
        await _dbContext.SaveChangesAsync();

        return productLayerActivity;
    }

    /// <summary>
    /// Creates and adds an activity associated with a step configuration.
    /// </summary>
    /// <returns>The created activity.</returns>
    public async Task<Activity> AddActivityForStepConfig(int productLayerStepConfigId)
    {
        var stepConfigActivity = new Activity
        {
            ProductLayerValidationStepConfigurationId = productLayerStepConfigId,
            CreatedAt = DateTime.UtcNow,
            Comment = "Test Activity for Step Configuration",
            ActivityType = ActivityType.StepEnabled
        };

        await _dbContext.Activities.AddAsync(stepConfigActivity);
        await _dbContext.SaveChangesAsync();

        return stepConfigActivity;
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new boundary.
    /// </summary>
    /// <param name="fileId">The ID of the file to associate with the boundary.</param>
    /// <returns>The created boundary.</returns>
    public Boundary CreateBoundaryPoco(int fileId)
    {
        var boundary = new Boundary
        {
            Name = "Test Boundary",
            VseFileId = fileId
        };

        return boundary;
    }
}
