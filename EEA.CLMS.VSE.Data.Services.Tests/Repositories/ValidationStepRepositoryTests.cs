using System.ComponentModel;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ValidationStepRepositoryTests
{
    private readonly ValidationJobRepository _validationJobRepository;
    private readonly ValidationStepRepository _validationStepRepository;
    private readonly ValidationDatasetTestManager _testManager;

    private readonly int _productLayerId;
    private readonly int _validationDatasetId;
    private readonly int _validationDatasetVersionId;
    private readonly int _validationDatasetModuleId;

    private ValidationStepRepositoryTests(DatabaseFixture fixture)
    {
        _validationJobRepository = new ValidationJobRepository(fixture.ApplicationDbContext);
        _validationStepRepository = new ValidationStepRepository(fixture.ApplicationDbContext);
        _testManager = new ValidationDatasetTestManager(fixture);

        //Create a reusable job
        var boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        var productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        var validationDatasetRepository = new ValidationDatasetRepository(fixture.ApplicationDbContext);
        var validationJobRepository = new ValidationJobRepository(fixture.ApplicationDbContext);
        var validationModuleRepository = new ValidationModuleRepository(fixture.ApplicationDbContext);
        var productLayerTestManager = new ProductLayerBoundaryTestManager(fixture);
        var testBoundaryFile = productLayerTestManager.CreateFile().Result;
        var testBoundary = productLayerTestManager.CreateBoundaryPoco(testBoundaryFile.VseFileId);
        var createdTestBoundary = boundaryRepository.Create(testBoundary).Result;
        var testProductLayer = productLayerTestManager.CreateProductLayerPoco(createdTestBoundary.BoundaryId);
        var createdTestProductLayer = productLayerRepository.Create(testProductLayer).Result;
        _productLayerId = createdTestProductLayer.ProductLayerId;
        var validationDataset = _testManager.CreateValidationDatasetPoco(createdTestProductLayer.ProductLayerId);
        _validationDatasetId = validationDatasetRepository.Create(validationDataset).Result;
        var validationDatasetVersion = _testManager.CreateValidationDatasetVersionPoco(_validationDatasetId);
        var blindValidationFile = _testManager.CreateFile(FileType.BlindValidation).Result;
        validationDatasetVersion.BlindValidationFileId = blindValidationFile.VseFileId;
        var createdValidationDatasetVersion = validationDatasetRepository.CreateValidationDatasetVersion(validationDatasetVersion).Result;
        _validationDatasetVersionId = createdValidationDatasetVersion.ValidationDatasetVersionId;
        var validationDatasetModule = _testManager.CreateValidationModulePoco(validationModuleRepository.GetAll().Result.Count + 1);
        var createdTestValidationModule = validationModuleRepository.Create(validationDatasetModule).Result;
        _validationDatasetModuleId = createdTestValidationModule.ValidationModuleId;        
    }

    public class CreateValidationStepTests(DatabaseFixture fixture) : ValidationStepRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation step is successfully created in the repository")]
        public async Task EnsureValidationStepSingleIsCreated()
        {
            // arrange
            var validationJobPoco = _testManager.CreateValidationJobPoco(_productLayerId, _validationDatasetId, _validationDatasetVersionId, _validationDatasetModuleId);
            var testValidationJob = await _validationJobRepository.Create(validationJobPoco);
            var validationStep = _testManager.CreateValidationStepPoco(testValidationJob.ValidationJobId);

            // act
            var success = await _validationStepRepository.BulkInsertValidationSteps([validationStep]);
            Assert.True(success);

            var retrievedSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(testValidationJob.ValidationJobId);

            // assert
            Assert.NotNull(retrievedSteps);
            Assert.Single(retrievedSteps);
            Assert.Equal(validationStep.Name, retrievedSteps[0].Name);
            Assert.Equal(validationStep.ValidationJobId, retrievedSteps[0].ValidationJobId);
            Assert.Equal(validationStep.IsManual, retrievedSteps[0].IsManual);
            Assert.Equal(validationStep.Status, retrievedSteps[0].Status);
        }

        [Fact]
        [Description("Ensures that multiple validation steps are successfully created in the repository")]
        public async Task EnsureValidationStepMultipleAreCreated()
        {
            // arrange
            var validationJobPoco = _testManager.CreateValidationJobPoco(_productLayerId, _validationDatasetId, _validationDatasetVersionId, _validationDatasetModuleId);
            var testValidationJob = await _validationJobRepository.Create(validationJobPoco);
            var validationStep1 = _testManager.CreateValidationStepPoco(testValidationJob.ValidationJobId);
            validationStep1.Name = "A";
            var validationStep2 = _testManager.CreateValidationStepPoco(testValidationJob.ValidationJobId);
            validationStep2.Name = "B";
            var validationStep3 = _testManager.CreateValidationStepPoco(testValidationJob.ValidationJobId);
            validationStep3.Name = "C";

            // act
            var success = await _validationStepRepository.BulkInsertValidationSteps([validationStep1, validationStep2, validationStep3]);
            Assert.True(success);

            var retrievedSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(testValidationJob.ValidationJobId);

            // assert
            Assert.NotNull(retrievedSteps);
            Assert.Equal(3, retrievedSteps.Count);
            Assert.Equal(validationStep1.Name, retrievedSteps[0].Name);
            Assert.Equal(validationStep1.ValidationJobId, retrievedSteps[0].ValidationJobId);
            Assert.Equal(validationStep1.IsManual, retrievedSteps[0].IsManual);
            Assert.Equal(validationStep1.Status, retrievedSteps[0].Status);
            Assert.Equal(validationStep2.Name, retrievedSteps[1].Name);
            Assert.Equal(validationStep2.ValidationJobId, retrievedSteps[1].ValidationJobId);
            Assert.Equal(validationStep2.IsManual, retrievedSteps[1].IsManual);
            Assert.Equal(validationStep2.Status, retrievedSteps[1].Status);
            Assert.Equal(validationStep3.Name, retrievedSteps[2].Name);
            Assert.Equal(validationStep3.ValidationJobId, retrievedSteps[2].ValidationJobId);
            Assert.Equal(validationStep3.IsManual, retrievedSteps[2].IsManual);
            Assert.Equal(validationStep3.Status, retrievedSteps[2].Status);
        }
    }
    public class UpdateValidationStepTests(DatabaseFixture fixture) : ValidationStepRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation step is successfully created and status updated")]
        public async Task EnsureValidationStepUpdateSuccessful()
        {
            // arrange
            var validationJobPoco = _testManager.CreateValidationJobPoco(_productLayerId, _validationDatasetId, _validationDatasetVersionId, _validationDatasetModuleId);
            var testValidationJob = await _validationJobRepository.Create(validationJobPoco);
            var validationStep = _testManager.CreateValidationStepPoco(testValidationJob.ValidationJobId);
            var success = await _validationStepRepository.BulkInsertValidationSteps([validationStep]);
            Assert.True(success);
            var retrievedSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(testValidationJob.ValidationJobId);
            Assert.NotNull(retrievedSteps);
            Assert.Single(retrievedSteps);
            Assert.Equal(Status.Started, retrievedSteps[0].Status);

            // act
            await _validationStepRepository.UpdateValidationStepStatus(retrievedSteps[0].ValidationStepId, Status.Complete);
            retrievedSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(testValidationJob.ValidationJobId);


            // assert
            Assert.NotNull(retrievedSteps);
            Assert.Single(retrievedSteps);
            Assert.Equal(Status.Complete, retrievedSteps[0].Status);
        }
    }

    public class GetValidationStepByIdTests(DatabaseFixture fixture) : ValidationStepRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation step is successfully selected")]
        public async Task EnsureValidationStepGetSuccessful()
        {
            // arrange
            var validationJobPoco = _testManager.CreateValidationJobPoco(_productLayerId, _validationDatasetId, _validationDatasetVersionId, _validationDatasetModuleId);
            var testValidationJob = await _validationJobRepository.Create(validationJobPoco);
            var validationStep = _testManager.CreateValidationStepPoco(testValidationJob.ValidationJobId);
            var success = await _validationStepRepository.BulkInsertValidationSteps([validationStep]);
            Assert.True(success);
            var retrievedSteps = await _validationStepRepository.GetValidationStepsByValidationJobId(testValidationJob.ValidationJobId);
            Assert.NotNull(retrievedSteps);
            Assert.Single(retrievedSteps);

            // act
            var singleStep = await _validationStepRepository.GetValidationStepById(retrievedSteps[0].ValidationStepId);

            // assert
            Assert.Equal(validationStep.Name, singleStep.Name);
            Assert.Equal(validationStep.StartedAt, singleStep.StartedAt);
            Assert.Equal(validationStep.IsManual, singleStep.IsManual);
            Assert.Equal(validationStep.Status, singleStep.Status);
            Assert.Equal(validationStep.StepOrder, singleStep.StepOrder);
        }

        [Fact]
        [Description("Ensures that an EntityNotFound exceptions is thrown  when validation step is successfully created and status updated")]
        public async Task EnsureValidationStepGetUnsuccessful_ThrowsEntityNotFoundException()
        {
            // arrange
            var invalidStepId = -1;

            // act and assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() =>
                _validationStepRepository.GetValidationStepById(invalidStepId)
            );
        }
    }
}
