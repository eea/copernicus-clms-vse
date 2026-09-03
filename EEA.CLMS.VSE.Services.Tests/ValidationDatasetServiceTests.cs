using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using EEA.CLMS.VSE.Core.Extensions;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class ValidationDatasetServiceTests
{
    private readonly IFixture _fixture;
    private readonly IValidationDatasetRepository _validationDatasetRepository;
    private readonly ValidationDatasetService _validationDatasetService;

    public ValidationDatasetServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _fixture.Customize(new NoCircularReferencesCustomization());

        _validationDatasetRepository = _fixture.Freeze<IValidationDatasetRepository>();
        _validationDatasetService = _fixture.Create<ValidationDatasetService>();

        _validationDatasetRepository.GetById(Arg.Any<int>(), Arg.Any<bool>()).Returns(_fixture.Create<ValidationDataset>());
    }

    public class GetFormattedVersion : ValidationDatasetServiceTests
    {
        public static TheoryData<DateTime, int, bool, string> Cases =
            new()
            {
                {
                    DateTime.Parse("2024-08-20"),
                    1,
                    true,
                    "Latest (v20240820.1)"
                },
                {
                    DateTime.Parse("2024-08-20"),
                    2,
                    false,
                    "v20240820.2"
                }
            };

        [Theory]
        [MemberData(nameof(Cases))]
        public void EnsureFormatted(DateTime created, int versionNumber, bool latest, string expected)
        {
            // act
            string formatted = created.GetFormattedVersion(versionNumber, latest);

            // assert
            Assert.Equal(expected, formatted);
        }
    }

    public class GetDisplayValidationDatasets : ValidationDatasetServiceTests
    {
        [Fact]
        [Description("Ensures that the display validation datasets are returned correctly")]
        public async Task ReturnsCorrectData()
        {
            // Arrange
            var validationDatasets = new List<ValidationDataset>
            {
                new()
                {
                    ValidationDatasetId = 1,
                    ProductLayerId = 1,
                    ProductLayer = new ProductLayer
                    {
                        ProductLayerName = "Test",
                        ProductLayerType = ProductLayerType.CategoricalRaster
                    },
                    ValidationJobs = new List<ValidationJob>
                    {
                        new() { JobStatus = Status.Started, CompletedAt = DateTime.UtcNow.AddDays(-1) },
                        new() { JobStatus = Status.Complete, CompletedAt = DateTime.UtcNow.AddDays(-2) }
                    }
                },
                new()
                {
                    ValidationDatasetId = 2,
                    ProductLayerId = 1,
                    ProductLayer = new ProductLayer
                    {
                        ProductLayerName = "Test",
                        ProductLayerType = ProductLayerType.CategoricalRaster
                    },
                    ValidationJobs = new List<ValidationJob>
                    {
                        new() { JobStatus = Status.Started, CompletedAt = DateTime.UtcNow.AddDays(-3) }
                    }
                }
            };

            _validationDatasetRepository.GetPageOfValidationDatasets(0, 10).Returns(validationDatasets);

            // Act
            var result = await _validationDatasetService.GetPaginatedDisplayValidationDatasets(1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Items.Count());
            Assert.All(result.Items, r => Assert.Contains(ActionType.History, r.Actions));
            Assert.Equal(1, result.Items.First().NumStartedValidations);
            Assert.Equal(1, result.Items.Last().NumStartedValidations);
        }

        [Fact]
        [Description("Ensures that an exception is thrown if there is an error in GetPaginatedDisplayValidationDatasets")]
        public async Task ThrowsExceptionOnError()
        {
            // Arrange
            _validationDatasetRepository.GetPageOfValidationDatasets(0, 10).Returns(Task.FromException<List<ValidationDataset>>(new Exception("Test exception")));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() => _validationDatasetService.GetPaginatedDisplayValidationDatasets(1, 10));
        }
    }

    public class CreateNewValidationDataset : ValidationDatasetServiceTests
    {
        [Fact]
        [Description("Ensures that a new validation dataset is created and its ID is returned")]
        public async Task ReturnsNewValidationDatasetId()
        {
            // Arrange
            _validationDatasetRepository.Create(Arg.Any<ValidationDataset>()).Returns(1);
            _validationDatasetRepository.CreateValidationDatasetVersion(Arg.Any<ValidationDatasetVersion>()).Returns(_fixture.Create<ValidationDatasetVersion>());

            var validationDatasetInputModel = _fixture.Create<ValidationDatasetInputModel>();

            // Act
            int result = await _validationDatasetService.CreateValidationDataset(validationDatasetInputModel);

            // Assert
            Assert.Equal(1, result);
        }
    }

    public class DeleteValidationDataset : ValidationDatasetServiceTests
    {
        [Fact]
        [Description("Ensures that a validation dataset is deleted")]
        public async Task DeletesValidationDataset()
        {
            // Arrange
            int validationDatasetId = 1;

            // Create a ValidationDataset with 0 jobs
            var validationDataset = _fixture.Build<ValidationDataset>()
                .With(v => v.ValidationJobs, new List<ValidationJob>())
                .Create();

            _validationDatasetRepository.GetById(validationDatasetId, true).Returns(validationDataset);

            _validationDatasetRepository.DeleteById(validationDatasetId).Returns(true);

            // Act
            bool result = await _validationDatasetService.DeleteValidationDataset(validationDatasetId);

            // Assert
            Assert.True(result);
        }

        [Fact]
        [Description("Ensures that returns false when the validation dataset is not found")]
        public async Task ReturnsFalseWhenNotFound()
        {
            // Arrange
            int validationDatasetId = 1;

            // Create a ValidationDataset with 0 jobs
            var validationDataset = _fixture.Build<ValidationDataset>()
                .With(v => v.ValidationJobs, new List<ValidationJob>())
                .Create();

            _validationDatasetRepository.GetById(validationDatasetId, true).Returns(validationDataset);

            _validationDatasetRepository.DeleteById(validationDatasetId).Returns(false);

            // Act & Assert
            Assert.False(await _validationDatasetService.DeleteValidationDataset(validationDatasetId));
        }

        [Fact]
        [Description("Ensures that an exception is thrown when attempting to delete a validation dataset with associated jobs")]
        public async Task ThrowsExceptionWhenDeletingDatasetWithJobs()
        {
            // Arrange
            int validationDatasetId = 1;

            // Create a ValidationDataset with associated jobs
            var validationDataset = _fixture.Build<ValidationDataset>()
                .With(v => v.ValidationJobs, new List<ValidationJob>
                {
                    new ValidationJob(),
                    new ValidationJob()
                })
                .Create();

            _validationDatasetRepository.GetById(validationDatasetId, true).Returns(validationDataset);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _validationDatasetService.DeleteValidationDataset(validationDatasetId));

            Assert.Equal("Cannot delete a validation dataset with associated jobs.", exception.Message);
        }
    }

    public class GetValidationDatasetEditInfo : ValidationDatasetServiceTests
    {
        [Fact]
        public async Task GetValidationDatasetEditInfoSuccess()
        {
            // Arrange
            int validationDatasetId = 1;
            var validationDataset = await _validationDatasetRepository.GetById(validationDatasetId, true);
            var latestVersion = validationDataset.ValidationDatasetVersions
                .OrderByDescending(x => x.CreatedAt)
                .First();

            // Act
            var result = await _validationDatasetService.GetValidationDatasetEditInfo(validationDatasetId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(validationDataset.ProductLayer.FormattedProductLayerName, result.ProductLayerName);
            Assert.Equal(validationDataset.ProductLayer.ProductLayerType, result.ProductLayerType);
            Assert.Equal(latestVersion.ValueColumn, result.ValueName);
            Assert.Equal(latestVersion.MapColumn, result.MapColumn);
        }
    }

    public class ValidationDatasetMapToViewModel : ValidationDatasetServiceTests
    {
        [Fact]
        public void GetValidationDatasetDisplayForValidationDatasetReturnsNewValidationDatasetDisplay()
        {
            //Arrange
            var validationDataset = new ValidationDataset();
            validationDataset.ProductLayerId = 1;
            validationDataset.ValidationDatasetId = 1;

            var productLayer = new ProductLayer();
            productLayer.ProductLayerId = 1;
            productLayer.ProductLayerName = "TestProductLayerName";
            productLayer.ProductLayerType = ProductLayerType.CategoricalRaster;
            validationDataset.ProductLayer = productLayer;

            //Act
            //More test cases for step count and actions
            var result = _validationDatasetService.GetValidationDatasetDisplayForValidationDataset(validationDataset, false, false, false);

            //Assert
            Assert.Equal(validationDataset.ProductLayerId, result.ProductLayerId);
            Assert.Equal(validationDataset.ValidationDatasetId, result.ValidationDatasetId);
            Assert.Equal(productLayer.FormattedProductLayerName, result.ProductLayerDisplayName);
            Assert.Equal(productLayer.ProductLayerType, result.ProductLayerType);
        }
    }
}
