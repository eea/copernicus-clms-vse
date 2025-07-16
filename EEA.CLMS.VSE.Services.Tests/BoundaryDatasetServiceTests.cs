using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class BoundaryDatasetServiceTests
{
    private readonly IFixture _fixture;
    private readonly IBoundaryRepository _boundaryRepository;
    private readonly BoundaryDatasetService _boundaryDatasetService;

    public BoundaryDatasetServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _boundaryRepository = _fixture.Freeze<IBoundaryRepository>();
        _boundaryDatasetService = _fixture.Create<BoundaryDatasetService>();
    }

    public class GetDisplayBoundaryDatasets : BoundaryDatasetServiceTests
    {
        [Fact]
        [Description("Ensures that the display boundary datasets are returned correctly when no product layers are associated")]
        public async Task ReturnsCorrectDataWhenNoProductLayersAssociated()
        {
            // Arrange
            var boundaries = new List<Boundary>
            {
                new() { BoundaryId = 1, Name = "Boundary 1" },
                new() { BoundaryId = 2, Name = "Boundary 2" }
            };

            _boundaryRepository.GetAllBoundaries().Returns(boundaries);
            _boundaryRepository.IsAssociatedWithProductLayer(Arg.Any<int>()).Returns(false);

            // Act
            var result = await _boundaryDatasetService.GetDisplayBoundaryDatasets();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Length);
            Assert.All(result, r => Assert.Contains(ActionType.Delete, r.Actions));
        }

        [Fact]
        [Description("Ensures that the display boundary datasets are returned correctly when some product layers are associated. Boundaries not associated with product layers should include the Delete action.")]
        public async Task ReturnsCorrectDataWhenSomeProductLayersAssociated()
        {
            // Arrange
            var boundaries = new List<Boundary>
            {
                new() { BoundaryId = 1, Name = "Boundary 1" },
                new() { BoundaryId = 2, Name = "Boundary 2" }
            };

            _boundaryRepository.GetAllBoundaries().Returns(boundaries);
            _boundaryRepository.IsAssociatedWithProductLayer(1).Returns(false);
            _boundaryRepository.IsAssociatedWithProductLayer(2).Returns(true);

            // Act
            var result = await _boundaryDatasetService.GetDisplayBoundaryDatasets();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Length);
            Assert.Contains(result, d => d.Id == 1 && d.Actions.Contains(ActionType.Delete)); // Boundary 1 can be deleted
            Assert.Contains(result, d => d.Id == 2 && !d.Actions.Contains(ActionType.Delete)); // Boundary 2 cannot be deleted
        }

        [Fact]
        [Description("Ensures that an exception is thrown if there is an error in GetDisplayBoundaryDatasets")]
        public async Task ThrowsExceptionOnError()
        {
            // Arrange
            _boundaryRepository.GetAllBoundaries().Returns(Task.FromException<List<Boundary>>(new Exception("Test exception")));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() => _boundaryDatasetService.GetDisplayBoundaryDatasets());
        }
    }

    public class CreateNewBoundaryDataset : BoundaryDatasetServiceTests
    {
        [Fact]
        [Description("Ensures that a new boundary dataset is created and its ID is returned")]
        public async Task ReturnsNewBoundaryId()
        {
            // Arrange
            var boundaryInputModel = new BoundaryDatasetInputModel
            {
                Name = "New Boundary",
                VseFileId = 1
            };

            var createdBoundary = new Boundary
            {
                BoundaryId = 1,
                Name = "New Boundary",
                VseFileId = 1
            };

            _boundaryRepository.Create(Arg.Any<Boundary>()).Returns(createdBoundary);

            // Act
            int result = await _boundaryDatasetService.CreateNewBoundaryDataset(boundaryInputModel);

            // Assert
            Assert.Equal(1, result);
        }

        [Fact]
        [Description("Ensures that an exception is thrown if the boundary name already exists")]
        public async Task EnsureExceptionIsThrownIfNameExists()
        {
            // Arrange
            var boundaryInputModel = new BoundaryDatasetInputModel
            {
                Name = "Existing Boundary",
                VseFileId = 1
            };

            _boundaryRepository.NameExists(Arg.Any<string>()).Returns(Task.FromResult(true));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<Exception>(async () =>
                await _boundaryDatasetService.CreateNewBoundaryDataset(boundaryInputModel));

            Assert.Equal("A boundary with the name 'Existing Boundary' already exists, boundary upload failed.", exception.Message);
        }
    }

    public class DeleteBoundaryDataset : BoundaryDatasetServiceTests
    {
        [Fact]
        [Description("Ensures that a boundary dataset is deleted and its ID is returned")]
        public async Task DeletesBoundaryAndReturnsId()
        {
            // Arrange
            int boundaryId = 1;

            _boundaryRepository.DeleteById(boundaryId).Returns(true);

            // Act
            int result = await _boundaryDatasetService.DeleteBoundaryDataset(boundaryId);

            // Assert
            Assert.Equal(boundaryId, result);
        }

        [Fact]
        [Description("Ensures that an exception is thrown when the boundary dataset is not found")]
        public async Task ThrowsExceptionWhenNotFound()
        {
            // Arrange
            int boundaryId = 1;

            _boundaryRepository.DeleteById(boundaryId).Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<HttpRequestException>(() => _boundaryDatasetService.DeleteBoundaryDataset(boundaryId));
            Assert.Equal($"Failed to find boundary dataset with ID {boundaryId}", exception.Message);
        }
    }
}
