using System.ComponentModel;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ProductLayerRepositoryTests
{
    private readonly ProductLayerRepository _productLayerRepository;
    private readonly ProductLayerBoundaryTestManager _testManager;
    private readonly Boundary _testBoundary;

    public ProductLayerRepositoryTests(DatabaseFixture fixture)
    {
        _productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        var boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        _testManager = new ProductLayerBoundaryTestManager(fixture);
        var testFile = _testManager.CreateFile().Result;
        _testBoundary = _testManager.CreateBoundaryPoco(testFile.VseFileId);
        boundaryRepository.Create(_testBoundary).Wait();
    }

    public class CreateProductLayerTests(DatabaseFixture fixture) : ProductLayerRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a product layer is successfully created in the repository")]
        public async Task EnsureProductLayerIsCreated()
        {
            // arrange
            var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);

            // act
            var createdProductLayer = await _productLayerRepository.Create(productLayer);

            // assert
            Assert.NotNull(createdProductLayer);
            Assert.Equal(productLayer.ProductLayerName, createdProductLayer.ProductLayerName);
            Assert.Equal(productLayer.BoundaryId, createdProductLayer.BoundaryId);
        }
    }

    public class DeleteProductLayerByIdTests(DatabaseFixture fixture) : ProductLayerRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a product layer is successfully deleted by ID")]
        public async Task EnsuresRecordDeleted()
        {
            // arrange

            var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            var createdProductLayer = await _productLayerRepository.Create(productLayer);

            var productLayerStepConfig = await _testManager.AddProductLayerValidationStepConfiguration(createdProductLayer.ProductLayerId);

            // Activity for product layer
            await _testManager.AddActivityForProductLayer(createdProductLayer.ProductLayerId);

            // Activity for step configuration
            await _testManager.AddActivityForStepConfig(productLayerStepConfig.ProductLayerValidationStepConfigurationId);

            // act
            bool deleted = await _productLayerRepository.DeleteById(createdProductLayer.ProductLayerId);
            var allProductLayers = await _productLayerRepository.GetPageOfProductLayers(0, int.MaxValue);

            // assert
            Assert.True(deleted);
            Assert.DoesNotContain(allProductLayers, p => p.ProductLayerId == createdProductLayer.ProductLayerId);
        }

        [Fact]
        [Description("Ensures that no deletion occurs for a non-existing product layer ID")]
        public async Task EnsureNoDeletionOnMissingProductLayer()
        {
            // arrange
            int nonExistentId = -1;

            // act
            bool deleted = await _productLayerRepository.DeleteById(nonExistentId);

            // assert
            Assert.False(deleted);
        }
    }

    public class GetProductLayerByIdTests(DatabaseFixture fixture) : ProductLayerRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a product layer is successfully retrieved by ID")]
        public async Task EnsureCorrectProductLayerIsRetrieved()
        {
            // arrange
            var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            var createdProductLayer = await _productLayerRepository.Create(productLayer);

            // act
            var retrievedProductLayer = await _productLayerRepository.GetById(createdProductLayer.ProductLayerId, false);

            // assert
            Assert.NotNull(retrievedProductLayer);
            Assert.Equal(createdProductLayer.ProductLayerId, retrievedProductLayer.ProductLayerId);
        }

        [Fact]
        [Description("Ensures that an exception is thrown for a non-existing product layer ID when throwOnNotFound is true")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _productLayerRepository.GetById(nonExistentId, true));
        }
    }

    public class GetPageOfProductLayers(DatabaseFixture fixture) : ProductLayerRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures we are able to properly page though a large dataset")]
        public async Task EnsurePaginationIsAccurate()
        {
            // arrange

            var existingRecords = await _productLayerRepository.GetPageOfProductLayers(0, int.MaxValue);

            // create 950 items, to ensure 10 pages, with the last being 50 items
            for (int i = 0; i < 950 - existingRecords.Count; i++)
            {
                var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
                await _productLayerRepository.Create(productLayer);
            }

            // act & assert
            for (int i = 0; i < 11; i++)
            {
                var results = await _productLayerRepository.GetPageOfProductLayers(i, 100);
                if (i < 9)
                {
                    Assert.Equal(100, results.Count);
                }
                else if (i == 9)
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
        }
    }

    public class UpdateProductLayerNameTests(DatabaseFixture fixture) : ProductLayerRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a product layer name is successfully updated")]
        public async Task EnsureSuccessOnProductLayerNameUpdate()
        {
            // arrange
            var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            var createdProductLayer = await _productLayerRepository.Create(productLayer);
            string newName = "Updated Product Layer Name";

            // act
            var updatedProductLayer = await _productLayerRepository.UpdateProductLayerName(createdProductLayer.ProductLayerId, newName);

            // assert
            Assert.NotNull(updatedProductLayer);
            Assert.Equal(newName, updatedProductLayer.ProductLayerName);
        }

        [Fact]
        [Description("Ensures that an exception is thrown when updating the name of a non-existing product layer")]
        public async Task ThrowsExceptionForNonExistentId()
        {
            // arrange
            int nonExistentId = -1;
            string newName = "Updated Product Layer Name";

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _productLayerRepository.UpdateProductLayerName(nonExistentId, newName));
        }
    }
}
