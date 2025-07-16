using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ProductLayerValidationStepRepositoryTests
{
    private readonly ProductLayerRepository _productLayerRepository;
    private readonly ProductLayerValidationStepRepository _productLayerValidationStepRepository;
    private readonly ProductLayerBoundaryTestManager _testManager;
    private readonly Boundary _testBoundary;

    public ProductLayerValidationStepRepositoryTests(DatabaseFixture fixture)
    {
        _productLayerRepository = new ProductLayerRepository(fixture.ApplicationDbContext);
        _productLayerValidationStepRepository = new ProductLayerValidationStepRepository(fixture.ApplicationDbContext);
        _testManager = new ProductLayerBoundaryTestManager(fixture);

        var boundaryRepository = new BoundaryRepository(fixture.ApplicationDbContext);
        var testFile = _testManager.CreateFile().Result;
        _testBoundary = _testManager.CreateBoundaryPoco(testFile.VseFileId);
        boundaryRepository.Create(_testBoundary).Wait();
    }

    public class InsertProductLayerValidationStepsForProductLayerTest(DatabaseFixture fixture) : ProductLayerValidationStepRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that for a given collection of steps, we are able to insert them all and retrieve them")]
        public async Task EnsureBulkInserted()
        {
            // arrange

            var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            var createdProductLayer = await _productLayerRepository.Create(productLayer);

            var bulkInsert = new List<ProductLayerStepConfigurationModel.ProductLayerStep>
            {
                new()
                {
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    Description = Guid.NewGuid().ToString(),
                    Order = 1,
                    DisplayName = Guid.NewGuid().ToString(),
                    StepType = StepType.Automatic,
                    FailEntireJobOnStepFailure = false,
                    AutomaticTaskArguments = new Dictionary<string, string>()
                },
                new()
                {
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    Description = Guid.NewGuid().ToString(),
                    Order = 2,
                    DisplayName = Guid.NewGuid().ToString(),
                    StepType = StepType.Manual,
                    FailEntireJobOnStepFailure = true,
                    AutomaticTaskArguments = new Dictionary<string, string>()
                }
            };

            // act
            bool bulkInsertResult = await _productLayerValidationStepRepository
                .InsertProductLayerValidationStepsForProductLayer(createdProductLayer.ProductLayerId,
                    bulkInsert.ToArray());

            // assert
            Assert.True(bulkInsertResult);

            var results = await _productLayerValidationStepRepository.GetProductLayerValidationStepConfigurationsByProductLayerId(createdProductLayer.ProductLayerId);

            // ensure data is valid
            Assert.Equal(2, results.Count());

            var firstResult = results.OrderBy(a => a.StepOrder).First();
            var secondResult = results.OrderBy(a => a.StepOrder).Last();

            Assert.Equal(bulkInsert.First().DisplayName, firstResult.ValidationStep);
            Assert.Equal(bulkInsert.First().Description, firstResult.ValidationStepDescription);
            Assert.Equal(bulkInsert.First().StepType, firstResult.StepType);
            Assert.Equal(bulkInsert.First().AutomaticTaskName, firstResult.AutomaticTaskName);
            Assert.Equal(JsonSerializer.Serialize(bulkInsert.First().AutomaticTaskArguments), firstResult.AutomaticTaskArguments);
            Assert.Equal(bulkInsert.First().Order, firstResult.StepOrder);
            Assert.Equal(bulkInsert.First().FailEntireJobOnStepFailure, firstResult.FailJobOnError);

            Assert.Equal(bulkInsert.Last().DisplayName, secondResult.ValidationStep);
            Assert.Equal(bulkInsert.Last().Description, secondResult.ValidationStepDescription);
            Assert.Equal(bulkInsert.Last().StepType, secondResult.StepType);
            Assert.Equal(bulkInsert.Last().AutomaticTaskName, secondResult.AutomaticTaskName);
            Assert.Equal(JsonSerializer.Serialize(bulkInsert.Last().AutomaticTaskArguments), secondResult.AutomaticTaskArguments);
            Assert.Equal(bulkInsert.Last().Order, secondResult.StepOrder);
            Assert.Equal(bulkInsert.Last().FailEntireJobOnStepFailure, secondResult.FailJobOnError);
        }
    }

    public class UpdateProductLayerValidationStepsForProductLayer(DatabaseFixture fixture) : ProductLayerValidationStepRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that for a given collection of steps, we are able to udpate them correctly")]
        public async Task EnsureBulkUpdated()
        {
            // arrange

            var productLayer = _testManager.CreateProductLayerPoco(_testBoundary.BoundaryId);
            var createdProductLayer = await _productLayerRepository.Create(productLayer);

            var bulkInsert = new List<ProductLayerStepConfigurationModel.ProductLayerStep>
            {
                new()
                {
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    Description = Guid.NewGuid().ToString(),
                    Order = 1,
                    DisplayName = Guid.NewGuid().ToString(),
                    StepType = StepType.Automatic,
                    FailEntireJobOnStepFailure = false,
                    AutomaticTaskArguments = new Dictionary<string, string>()
                },
                new()
                {
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    Description = Guid.NewGuid().ToString(),
                    Order = 2,
                    DisplayName = Guid.NewGuid().ToString(),
                    StepType = StepType.Manual,
                    FailEntireJobOnStepFailure = true,
                    AutomaticTaskArguments = new Dictionary<string, string>()
                }
            };

            bool bulkInsertResult = await _productLayerValidationStepRepository
                .InsertProductLayerValidationStepsForProductLayer(createdProductLayer.ProductLayerId,
                    bulkInsert.ToArray());

            var results = await _productLayerValidationStepRepository
                .GetProductLayerValidationStepConfigurationsByProductLayerId(createdProductLayer.ProductLayerId);

            // update the results to pass back in for update
            string automaticTaskNameOne = Guid.NewGuid().ToString();
            string descriptionOne = Guid.NewGuid().ToString();
            string displayNameOne = Guid.NewGuid().ToString();

            results.First().AutomaticTaskName = automaticTaskNameOne;
            results.First().ValidationStepDescription = descriptionOne;
            results.First().ValidationStep = displayNameOne;

            string automaticTaskNameTwo = Guid.NewGuid().ToString();
            string descriptionTwo = Guid.NewGuid().ToString();
            string displayNameTwo = Guid.NewGuid().ToString();

            results.Last().AutomaticTaskName = automaticTaskNameTwo;
            results.Last().ValidationStepDescription = descriptionTwo;
            results.Last().ValidationStep = displayNameTwo;


            // act
            bool bulkUpdated = await _productLayerValidationStepRepository.UpdateProductLayerValidationStepsForProductLayer(results);

            // assert

            // get the records again
            results = await _productLayerValidationStepRepository.GetProductLayerValidationStepConfigurationsByProductLayerId(createdProductLayer.ProductLayerId);

            Assert.True(bulkInsertResult);
            Assert.True(bulkUpdated);


            // ensure data is valid
            Assert.Equal(2, results.Count());

            var firstResult = results.OrderBy(a => a.StepOrder).First();
            var secondResult = results.OrderBy(a => a.StepOrder).Last();

            Assert.Equal(displayNameOne, firstResult.ValidationStep);
            Assert.Equal(descriptionOne, firstResult.ValidationStepDescription);
            Assert.Equal(automaticTaskNameOne, firstResult.AutomaticTaskName);

            Assert.Equal(displayNameTwo, secondResult.ValidationStep);
            Assert.Equal(descriptionTwo, secondResult.ValidationStepDescription);
            Assert.Equal(automaticTaskNameTwo, secondResult.AutomaticTaskName);
        }
    }
}
