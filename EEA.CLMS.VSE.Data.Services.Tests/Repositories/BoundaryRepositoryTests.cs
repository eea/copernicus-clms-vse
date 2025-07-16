using System.ComponentModel;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class BoundaryRepositoryTests
{
    private readonly BoundaryRepository _boundaryRepository;
    private readonly ProductLayerRepository _productLayerRepository;
    private readonly DatabaseFixture _fixture;
    private readonly ProductLayerBoundaryTestManager _boundaryTestManager;
    private readonly VSEFile _testFile;

    private BoundaryRepositoryTests(DatabaseFixture fixture)
    {
        _boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        _productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        _boundaryTestManager = new ProductLayerBoundaryTestManager(fixture);
        _testFile = _boundaryTestManager.CreateFile().Result;
    }

    public class CreateBoundaryTests(DatabaseFixture fixture) : BoundaryRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a boundary is successfully created in the repository")]
        public async Task Success()
        {
            // arrange
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);

            // act
            var createdBoundary = await _boundaryRepository.Create(boundary);

            // assert
            Assert.NotNull(createdBoundary);
            Assert.Equal(boundary.Name, createdBoundary.Name);
            Assert.Equal(boundary.VseFileId, createdBoundary.VseFileId);
        }
    }

    public class DeleteBoundaryByIdTests(DatabaseFixture fixture) : BoundaryRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a boundary is successfully deleted by ID")]
        public async Task EnsuresRecordDeleted()
        {
            // arrange
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            var createdBoundary = await _boundaryRepository.Create(boundary);

            // act
            bool deleted = await _boundaryRepository.DeleteById(createdBoundary.BoundaryId);
            var allBoundaries = await _boundaryRepository.GetAllBoundaries();

            // assert
            Assert.True(deleted);
            Assert.DoesNotContain(allBoundaries, b => b.BoundaryId == createdBoundary.BoundaryId);
        }

        [Fact]
        [Description("Ensures that no deletion occurs for a non-existing boundary ID")]
        public async Task EnsureNoDeletionOnMissingBoundary()
        {
            // arrange
            int nonExistentId = -1;

            // act
            bool deleted = await _boundaryRepository.DeleteById(nonExistentId);

            // assert
            Assert.False(deleted);
        }
    }

    public class GetBoundaryByIdTests(DatabaseFixture fixture) : BoundaryRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a boundary is successfully retrieved by ID")]
        public async Task Success()
        {
            // arrange
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            var createdBoundary = await _boundaryRepository.Create(boundary);

            // act
            var retrievedBoundary = await _boundaryRepository.GetById(createdBoundary.BoundaryId, false);

            // assert
            Assert.NotNull(retrievedBoundary);
            Assert.Equal(createdBoundary.BoundaryId, retrievedBoundary.BoundaryId);
        }

        [Fact]
        [Description("Ensures that an exception is thrown for a non-existing boundary ID when throwOnNotFound is true")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _boundaryRepository.GetById(nonExistentId, true));
        }
    }

    public class GetAllBoundariesTests(DatabaseFixture fixture) : BoundaryRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that all boundaries are successfully retrieved")]
        public async Task Success()
        {
            // arrange
            var boundaryOne = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            var boundaryTwo = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            await _boundaryRepository.Create(boundaryOne);
            await _boundaryRepository.Create(boundaryTwo);

            // act
            var boundaries = await _boundaryRepository.GetAllBoundaries();

            // assert
            Assert.NotNull(boundaries);
            Assert.True(boundaries.Count >= 2);
            Assert.Contains(boundaries, b => b.Name == "Test Boundary");
        }
    }

    public class IsAssociatedWithProductLayerTests(DatabaseFixture fixture) : BoundaryRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that the boundary is correctly associated with a product layer")]
        public async Task Success()
        {
            // arrange
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            var createdBoundary = await _boundaryRepository.Create(boundary);
            var productLayer = _boundaryTestManager.CreateProductLayerPoco(createdBoundary.BoundaryId);
            var createdProductLayer = await _productLayerRepository.Create(productLayer);

            // act
            bool isAssociated = await _boundaryRepository.IsAssociatedWithProductLayer(createdBoundary.BoundaryId);

            // assert
            Assert.True(isAssociated);
        }

        [Fact]
        [Description("Ensures that the association with a product layer is correctly identified as false")]
        public async Task NoAssociation()
        {
            // arrange
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            var createdBoundary = await _boundaryRepository.Create(boundary);

            // act
            bool isAssociated = await _boundaryRepository.IsAssociatedWithProductLayer(createdBoundary.BoundaryId);

            // assert
            Assert.False(isAssociated);
        }
    }

    public class NameExistsTests(DatabaseFixture fixture) : BoundaryRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that NameExists returns true when a boundary with the given name exists")]
        public async Task EnsureTrueWhenNameExists()
        {
            // Arrange
            var existingBoundaryName = "Test Boundary";
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            await _boundaryRepository.Create(boundary);

            // Act
            var result = await _boundaryRepository.NameExists(existingBoundaryName);

            // Assert
            Assert.True(result);
        }

        [Fact]
        [Description("Ensures that NameExists returns false when a boundary with the given name does not exist")]
        public async Task EnsureFalseWhenNameDoesNotExist()
        {
            // Arrange
            var nonExistingBoundaryName = "NonExistingBoundary";

            // Add a boundary just to make it more realistic
            var boundary = _boundaryTestManager.CreateBoundaryPoco(_testFile.VseFileId);
            await _boundaryRepository.Create(boundary);

            // Act
            var result = await _boundaryRepository.NameExists(nonExistingBoundaryName);

            // Assert
            Assert.False(result);
        }
    }
}
