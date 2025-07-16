using System.ComponentModel;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ValidationDatasetRepositoryTests
{
    private readonly ValidationDatasetRepository _validationDatasetRepository;
    private readonly ValidationDatasetTestManager _validationDatasetTestManager;
    private readonly VSEFile _testBlindValidationFile;
    private readonly VSEFile _testPlausibilityValidationFile;
    private readonly ProductLayer _testProductLayer;

    private ValidationDatasetRepositoryTests(DatabaseFixture fixture)
    {
        _validationDatasetRepository = new ValidationDatasetRepository(fixture.ApplicationDbContext);
        _validationDatasetTestManager = new ValidationDatasetTestManager(fixture);
        _testBlindValidationFile = _validationDatasetTestManager.CreateFile(VSE.Core.FileType.BlindValidation).Result;
        _testPlausibilityValidationFile = _validationDatasetTestManager.CreateFile(VSE.Core.FileType.PlausibilityValidation).Result;

        //Create a reusable product layer For all datasets to connect to
        var boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        var productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        var productLayerTestManager = new ProductLayerBoundaryTestManager(fixture);
        var testBoundaryFile = productLayerTestManager.CreateFile().Result;
        var testBoundary = productLayerTestManager.CreateBoundaryPoco(testBoundaryFile.VseFileId);
        var createdTestBoundary =  boundaryRepository.Create(testBoundary).Result;
        var testProductLayer = productLayerTestManager.CreateProductLayerPoco(createdTestBoundary.BoundaryId);
        _testProductLayer = productLayerRepository.Create(testProductLayer).Result;
    }

    public class CreateValidationDatasetTests(DatabaseFixture fixture) : ValidationDatasetRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation dataset is successfully created in the repository")]
        public async Task Success()
        {
            // arrange
            var validationDataset = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);

            // act
            var createdValidationDatasetId = await _validationDatasetRepository.Create(validationDataset);
            var createdValidationDataset = await _validationDatasetRepository.GetById(createdValidationDatasetId, true);

            // assert
            Assert.NotNull(createdValidationDataset);
            Assert.Equal(validationDataset.ProductLayerId, createdValidationDataset.ProductLayerId);
        }
    }

    public class CreateValidationDatasetVersionTests(DatabaseFixture fixture) : ValidationDatasetRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation dataset version is successfully created in the repository")]
        public async Task Success()
        {
            // arrange

            var validationDataset = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
            var createdValidationDatasetId = await _validationDatasetRepository.Create(validationDataset);
            var validationDatasetVersion = _validationDatasetTestManager.CreateValidationDatasetVersionPoco(createdValidationDatasetId);
            var blindValidationFile = await _validationDatasetTestManager.CreateFile(VSE.Core.FileType.BlindValidation);
            validationDatasetVersion.BlindValidationFileId = blindValidationFile.VseFileId;

            // act
            var createdValidationDatasetVersion = await _validationDatasetRepository.CreateValidationDatasetVersion(validationDatasetVersion);

            // assert
            Assert.NotNull(createdValidationDatasetVersion);
            Assert.Equal(validationDatasetVersion.CreatedAt, createdValidationDatasetVersion.CreatedAt);
        }
    }

    public class DeleteValidationDatasetByIdTests(DatabaseFixture fixture) : ValidationDatasetRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation dataset is successfully deleted by ID")]
        public async Task EnsuresRecordDeleted()
        {
            // arrange

            // Create a validation dataset
            var validationDataset = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
            var createdValidationDatasetId = await _validationDatasetRepository.Create(validationDataset);

            // Create a validation dataset version associated with the dataset
            var validationDatasetVersion = _validationDatasetTestManager.CreateValidationDatasetVersionPoco(createdValidationDatasetId);

            // Create associated files and link them to the version
            var plausibilityValidationFile = await _validationDatasetTestManager.CreateFile(VSE.Core.FileType.PlausibilityValidation);
            var blindValidationFile = await _validationDatasetTestManager.CreateFile(VSE.Core.FileType.BlindValidation);

            validationDatasetVersion.PlausibilityValidationFileId = plausibilityValidationFile.VseFileId;
            validationDatasetVersion.BlindValidationFileId = blindValidationFile.VseFileId;

            // Save the validation dataset version via the repository
            await _validationDatasetRepository.CreateValidationDatasetVersion(validationDatasetVersion);

            // Create an activity associated with the validation dataset version
            await _validationDatasetTestManager.CreateActivity(createdValidationDatasetId, validationDatasetVersion.ValidationDatasetVersionId);

            // act
            bool deleted = await _validationDatasetRepository.DeleteById(createdValidationDatasetId);
            var allValidationDatasets = await _validationDatasetRepository.GetPageOfValidationDatasets(0, 999);

            // assert
            // Given the foreign key constraints, a successful deletion suggests the dependant datasets have also been deleted
            Assert.True(deleted);
            Assert.DoesNotContain(allValidationDatasets, b => b.ValidationDatasetId == createdValidationDatasetId);
        }

        [Fact]
        [Description("Ensures that no deletion occurs for a non-existing validation dataset ID")]
        public async Task EnsureNoDeletionOnMissingValidationDataset()
        {
            // arrange
            int nonExistentId = -1;

            // act
            bool deleted = await _validationDatasetRepository.DeleteById(nonExistentId);

            // assert
            Assert.False(deleted);
        }
    }

    public class GetValidationDatasetByIdTests(DatabaseFixture fixture) : ValidationDatasetRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a validation dataaset is successfully retrieved by ID")]
        public async Task Success()
        {
            // arrange
            var validationDataset = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
            var createdValidationDatasetId = await _validationDatasetRepository.Create(validationDataset);

            // act
            var retrievedValidationDataset = await _validationDatasetRepository.GetById(createdValidationDatasetId, false);

            // assert
            Assert.NotNull(retrievedValidationDataset);
            Assert.Equal(createdValidationDatasetId, retrievedValidationDataset.ValidationDatasetId);
        }

        [Fact]
        [Description("Ensures that an exception is thrown for a non-existing validation dataset ID when throwOnNotFound is true")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _validationDatasetRepository.GetById(nonExistentId, true));
        }
    }

    public class GetAllValidationDatasetTests(DatabaseFixture fixture) : ValidationDatasetRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that all validation datasets are successfully retrieved")]
        public async Task Success()
        {
            // arrange
            var validationDatasetOne = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
            var validationDatasetTwo = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
            await _validationDatasetRepository.Create(validationDatasetOne);
            await _validationDatasetRepository.Create(validationDatasetTwo);

            // act
            var validationDatasets = await _validationDatasetRepository.GetPageOfValidationDatasets(0, 999);
            var validationDatasetsCount = await _validationDatasetRepository.GetCountOfAllValidationDatasets();

            // assert
            Assert.NotNull(validationDatasets);
            Assert.True(validationDatasets.Count >= 2);
            Assert.Equal(validationDatasets.Count, validationDatasetsCount);
        }
    }

    public class GetByProductLayerIdTests(DatabaseFixture fixture) : ValidationDatasetRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a ValidationDataset is successfully retrieved using a ProductLayerId")]
        public async Task Success()
        {
            // arrange
            var validationDataset = _validationDatasetTestManager.CreateValidationDatasetPoco(_testProductLayer.ProductLayerId);
            await _validationDatasetRepository.Create(validationDataset);

            // act
            var result = await _validationDatasetRepository.GetByProductLayerId(_testProductLayer.ProductLayerId, throwOnNotFound: false);

            // assert
            Assert.NotNull(result);
            Assert.Equal(_testProductLayer.ProductLayerId, result.ProductLayerId);
        }

        [Fact]
        [Description("Ensures that null is returned when ValidationDataset is not found and throwOnNotFound is false")]
        public async Task ReturnNullWhenNotFoundAndThrowOnNotFoundIsFalse()
        {
            // arrange
            var nonExistentProductLayerId = -1;

            // act
            var result = await _validationDatasetRepository.GetByProductLayerId(nonExistentProductLayerId, throwOnNotFound: false);

            // assert
            Assert.Null(result);
        }

        [Fact]
        [Description("Ensures that an EntityNotFoundException is thrown when ValidationDataset is not found and throwOnNotFound is true")]
        public async Task ThrowExceptionWhenNotFoundAndThrowOnNotFoundIsTrue()
        {
            // arrange
            var nonExistentProductLayerId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _validationDatasetRepository.GetByProductLayerId(nonExistentProductLayerId, throwOnNotFound: true));
        }
    }

}
