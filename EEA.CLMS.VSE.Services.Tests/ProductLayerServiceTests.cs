using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using EEA.CLMS.VSE.Services.Tests.Fixtures;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EEA.CLMS.VSE.Services.Tests;

public class ProductLayerServiceTests
{
    private readonly IFixture _fixture;

    protected ProductLayerServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _fixture.Customize(new NoCircularReferencesCustomization());
    }

    /// <summary>
    /// create a product layer service
    /// </summary>
    /// <param name="productLayerRepo">The product layer repo sometimes needs to be substituted. Supplying this will sub it out</param>
    /// <returns></returns>
    private ProductLayerService GetProductLayerService(IProductLayerRepository? productLayerRepo = null, IProductLayerValidationStepRepository? productLayerValidationStepRepository = null)
    {
        var productLayerService = new ProductLayerService(
            productLayerRepo ?? _fixture.Freeze<IProductLayerRepository>(),
            _fixture.Freeze<IValidationDatasetRepository>(),
            _fixture.Freeze<IS3FileManager>(),
            _fixture.Freeze<IS3FileConfigurationService>(),
            _fixture.Freeze<IS3FileManager>(),
            _fixture.Freeze<ILogger<ProductLayerService>>(),
            _fixture.Freeze<IProductLayerStepConfigurationService>(),
            productLayerValidationStepRepository ?? _fixture.Freeze<IProductLayerValidationStepRepository>(),
            _fixture.Freeze<IActivityService>());
        return productLayerService;
    }

    public class GetPaginatedDisplayProductLayers : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures we correctly format the results from the paginated data")]
        public async void EnsurePaginationCorrect()
        {
            // arrange

            // mock asking for the first page of 5 product layers
            _fixture.Freeze<IProductLayerRepository>()
                .GetPageOfProductLayers(0, 5)
                .Returns(new List<ProductLayer>
                {
                    _fixture.Create<ProductLayer>(),
                    _fixture.Create<ProductLayer>(),
                    _fixture.Create<ProductLayer>(),
                    _fixture.Create<ProductLayer>(),
                    _fixture.Create<ProductLayer>()
                });

            _fixture.Freeze<IProductLayerRepository>()
                .GetCountOfAllProductLayers().Returns(10);

            var productLayerService = GetProductLayerService();

            // act
            var results = await productLayerService.GetPaginatedDisplayProductLayers(1, 5);

            // assert
            Assert.Equal(10, results.TotalItems);
            Assert.Equal(5, results.PageSize);
            Assert.Equal(1, results.CurrentPage);
            Assert.Equal(5, results.Items.Count);
        }

        [Fact]
        [Description("Ensure we cannot zero index the call")]
        public async void EnsureThrowsOnZeroIndexedCall()
        {
            // arrange
            var productLayerService = GetProductLayerService();

            // act and assert
            await Assert.ThrowsAsync<ArgumentException>(() => productLayerService.GetPaginatedDisplayProductLayers(0, 5));
        }
    }

    public class GetAllProductLayerNameAndIds : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that the dictionary of product layers returned reflects the product layer database")]
        public async void EnsureFormattedProductLayers()
        {
            // arrange

            var productLayers = new List<ProductLayer> { _fixture.Create<ProductLayer>(), _fixture.Create<ProductLayer>(), _fixture.Create<ProductLayer>() };

            _fixture.Freeze<IProductLayerRepository>()
                .GetPageOfProductLayers(0, int.MaxValue)
                .Returns(productLayers);

            var productLayerService = GetProductLayerService();

            // act
            var results = await productLayerService.GetAllProductLayerNameAndIds();

            // assert
            Assert.True(results.Count == 3);

            // ensures it's ordered properly
            Assert.Equal(productLayers.OrderBy(a => a.ProductLayerName).ThenBy(a => a.Years).First().ProductLayerId, results.First().Key);
            Assert.Equal(productLayers.OrderBy(a => a.ProductLayerName).ThenBy(a => a.Years).Last().ProductLayerId, results.Last().Key);
        }
    }

    public class GetProductLayerNameAndIdsNotAttachedToDataset : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that the dictionary of product layers returned reflects the product layer database")]
        public async void EnsureFormattedProductLayers()
        {
            // arrange

            // dataset attached to one product - should not be included in the result
            var attachedProduct = _fixture.Create<ProductLayer>();
            var validationDataset = _fixture.Create<ValidationDataset>();
            validationDataset.ProductLayerId = attachedProduct.ProductLayerId;

            var productLayers = new List<ProductLayer> { attachedProduct, _fixture.Create<ProductLayer>(), _fixture.Create<ProductLayer>(), _fixture.Create<ProductLayer>() }; 

            _fixture.Freeze<IProductLayerRepository>()
                .GetPageOfProductLayers(0, int.MaxValue)
                .Returns(productLayers);
            _fixture.Freeze<IValidationDatasetRepository>()
                .GetPageOfValidationDatasets(0, int.MaxValue)
                .Returns([validationDataset]);

            var productLayerService = GetProductLayerService();

            // act
            var results = await productLayerService.GetProductLayerNameAndIdsNotAttachedToDataset();

            // assert
            Assert.True(results.Count == 3);

            // ensures it's ordered properly
            Assert.Equal(productLayers.Where(x => x.ProductLayerId != attachedProduct.ProductLayerId).OrderBy(a => a.ProductLayerName).ThenBy(a => a.Years).First().ProductLayerId, results.First().Key);
            Assert.Equal(productLayers.Where(x => x.ProductLayerId != attachedProduct.ProductLayerId).OrderBy(a => a.ProductLayerName).ThenBy(a => a.Years).Last().ProductLayerId, results.Last().Key);
        }
    }

    public class DeleteProductLayerConfiguration : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that we correctly handle deletion")]
        public async void EnsureWeDeleteProperly()
        {
            // arrange
            var productLayerService = GetProductLayerService();

            _fixture
                .Freeze<IProductLayerRepository>()
                .DeleteById(1)
                .Returns(true);

            // act
            bool result = await productLayerService.DeleteProductLayerConfiguration(1);

            // assert
            Assert.True(result);
        }
    }

    public class GetProductLayerById : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that we correctly call the DAL method, n.b. other tests ensure the ProductLayerDisplay is correctly formatted")]
        public async void EnsureWeRetrieveFormattedResult()
        {
            // arrange
            var productLayerService = GetProductLayerService();

            _fixture
                .Freeze<IProductLayerRepository>()
                .GetById(1, true)
                .Returns(_fixture.Create<ProductLayer>());

            // act
            var productLayer = await productLayerService.GetProductLayerById(1);

            // assert
            Assert.NotNull(productLayer);
        }
    }

    public class GetProductLayerType : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that we correctly call the DAL method and return the product layer type")]
        public async void EnsureWeRetrieveProductLayerType()
        {
            // arrange
            var productLayerService = GetProductLayerService();

            var productLayer = _fixture.Create<ProductLayer>();

            _fixture
                .Freeze<IProductLayerRepository>()
                .GetById(1, true)
                .Returns(productLayer);

            // act
            var productLayerType = await productLayerService.GetProductLayerType(1);

            // assert
            Assert.Equal(productLayer.ProductLayerType, productLayerType);
        }
    }

    public class GetAvailableInternalDatasets : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that we are able to get all of the valid containers and that the appropriate parameters are used for wiring up S3")]
        public async void EnsureThatChildContainersAreResolved()
        {
            // arrange
            var productLayerService = GetProductLayerService();

            _fixture
                .Freeze<IS3FileConfigurationService>()
                .BucketName
                .Returns("BucketName");

            _fixture
                .Freeze<IS3FileManager>()
                .GetChildContainersAsync("BucketName", null)
                .Returns(["One", "Two"]);

            // act
            string[] containers = await productLayerService.GetAvailableInternalDatasets();

            // assert
            Assert.Equal(2, containers.Length);
            Assert.Equal("One", containers.First());
            Assert.Equal("Two", containers.Last());
        }
    }

    public class UpdateProductLayerConfiguration : ProductLayerServiceTests
    {
        [Fact]
        [Description("We should have two affected rows when updating the config, as both IsEnabled have been changed")]
        public async void EnsuresWeUpdateStepsWhenChangesSeen()
        {
            // arrange
            var productLayer = _fixture.Freeze<ProductLayer>();


            GetConfigForUpdate(out var existingConfig, out var newConfig);

            // set the config as enabled for both
            newConfig.First().IsEnabled = true;
            newConfig.Last().IsEnabled = true;

            // sub out the product layer repo, so we can validate calls
            var productLayerStepRepo = Substitute.For<IProductLayerValidationStepRepository>();

            productLayerStepRepo
                .GetProductLayerValidationStepConfigurationsByProductLayerId(productLayer.ProductLayerId)
                .Returns(existingConfig);

            var productLayerService = GetProductLayerService(null, productLayerStepRepo);
            _fixture
                .Freeze<IActivityService>()
                .CreateActivityForProductLayer(ActivityType.StepEnabled, productLayer.ProductLayerId, Arg.Any<int>())
                .Returns(_fixture.Create<ActivityDisplay>());

            // act
            int result = await productLayerService.UpdateProductLayerConfiguration(productLayer.ProductLayerId, productLayer.ProductLayerName, newConfig.ToArray());

            // assert
            Assert.Equal(2, result);

            // ensures we upserted the new data
            await productLayerStepRepo.Received(1).UpdateProductLayerValidationStepsForProductLayer(Arg.Any<IEnumerable<ProductLayerValidationStepConfiguration>>());
        }

        [Fact]
        [Description("We should not invoke the update to the steps if no change to the config")]
        public async void EnsuresWeDontUpdateStepsWhenNoChangesSeen()
        {
            // arrange
            var productLayer = _fixture.Freeze<ProductLayer>();

            GetConfigForUpdate(out var existingConfig, out var newConfig);

            // sub out the product layer repo, so we can validate calls
            var productLayerStepRepo = Substitute.For<IProductLayerValidationStepRepository>();

            productLayerStepRepo
                .GetProductLayerValidationStepConfigurationsByProductLayerId(productLayer.ProductLayerId)
                .Returns(existingConfig);

            var productLayerService = GetProductLayerService(null, productLayerStepRepo);

            // act
            int result = await productLayerService.UpdateProductLayerConfiguration(productLayer.ProductLayerId, productLayer.ProductLayerName, newConfig.ToArray());

            // assert

            // should be no rows affected
            Assert.Equal(0, result);

            // ensures we didn't do an upsert
            await productLayerStepRepo.Received(0).UpdateProductLayerValidationStepsForProductLayer(Arg.Any<IEnumerable<ProductLayerValidationStepConfiguration>>());
        }

        [Fact]
        [Description("We should not invoke the update to the steps when a step with PreventDisable is disabled")]
        public async void EnsuresWeDontUpdateStepsWhenAlwaysEnableStepIsDisabled()
        {
            // arrange
            var productLayer = _fixture.Freeze<ProductLayer>();

            GetConfigForUpdate(out var existingConfig, out var newConfig);
            existingConfig.ForEach(x => x.PreventDisable = true);
            newConfig.ForEach(x => x.PreventDisable = true);

            existingConfig.ForEach(x => x.IsEnabled = true);
            newConfig.ForEach(x => x.IsEnabled = false);

            // sub out the product layer repo, so we can validate calls
            var productLayerStepRepo = Substitute.For<IProductLayerValidationStepRepository>();

            productLayerStepRepo
                .GetProductLayerValidationStepConfigurationsByProductLayerId(productLayer.ProductLayerId)
                .Returns(existingConfig);

            var productLayerService = GetProductLayerService(null, productLayerStepRepo);

            // act
            int result = await productLayerService.UpdateProductLayerConfiguration(productLayer.ProductLayerId, productLayer.ProductLayerName, newConfig.ToArray());

            // assert

            // should be no rows affected
            Assert.Equal(0, result);

            // ensures we didn't do an upsert
            await productLayerStepRepo.Received(0).UpdateProductLayerValidationStepsForProductLayer(Arg.Any<IEnumerable<ProductLayerValidationStepConfiguration>>());
        }

        /// <summary>
        /// sets a consistent config
        /// </summary>
        /// <param name="existingConfig"></param>
        /// <param name="newConfig"></param>
        /// <returns></returns>
        private void GetConfigForUpdate(out List<ProductLayerValidationStepConfiguration> existingConfig, out List<ProductLayerValidationStepConfigurationDisplay> newConfig)
        {
            newConfig = new List<ProductLayerValidationStepConfigurationDisplay>
            {
                _fixture.Create<ProductLayerValidationStepConfigurationDisplay>(),
                _fixture.Create<ProductLayerValidationStepConfigurationDisplay>()
            };

            existingConfig = new List<ProductLayerValidationStepConfiguration>
            {
                _fixture.Create<ProductLayerValidationStepConfiguration>(),
                _fixture.Create<ProductLayerValidationStepConfiguration>()
            };

            // set the primary keys, to match in the method
            newConfig.First().StepId = 1;
            newConfig.Last().StepId = 2;
            existingConfig.First().ProductLayerValidationStepConfigurationId = 1;
            existingConfig.Last().ProductLayerValidationStepConfigurationId = 2;

            // set the enabled flags on all to be false by default
            newConfig.First().IsEnabled = newConfig.Last().IsEnabled = existingConfig.First().IsEnabled = existingConfig.Last().IsEnabled = false;
            newConfig.First().PreventDisable = newConfig.Last().PreventDisable = existingConfig.First().PreventDisable = existingConfig.Last().PreventDisable = false;
        }
    }

    public class CreateNewProductLayerConfiguration : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that we correctly create a given product layer")]
        public async void EnsuresProductLayerCreated()
        {
            // arrange
            var productLayerService = GetProductLayerService();

            var productLayerInputModel = _fixture.Create<ProductLayerInputModel>();
            productLayerInputModel.EstimatorMethod = EstimatorMethod.StratifiedEstimator;

            var productLayer = _fixture.Freeze<ProductLayer>();

            _fixture.Freeze<IProductLayerRepository>()
                .Create(Arg.Any<ProductLayer>())
                .Returns(productLayer);

            _fixture.Freeze<IProductLayerStepConfigurationService>()
                .GetProductLayerStepConfigurationByProductLayerType(productLayerInputModel.ProductLayerType.Value)
                .Returns(_fixture.Freeze<ProductLayerStepConfigurationModel>());


            // act
            int result = await productLayerService.CreateNewProductLayerConfiguration(productLayerInputModel);

            // assert
            Assert.Equal(productLayer.ProductLayerId, result);
            Assert.NotNull(productLayerInputModel.EstimatorMethod);
        }

        [Fact]
        [Description("Ensures that if the product layer creation fails, we rollback")]
        public async void EnsuresProductLayerRolledBack()
        {
            // arrange

            var productLayerInputModel = _fixture.Create<ProductLayerInputModel>();
            productLayerInputModel.EstimatorMethod = EstimatorMethod.StratifiedEstimator;

            var productLayer = _fixture.Freeze<ProductLayer>();

            // sub out the product layer repo, so we can validate calls
            var productLayerRepo = Substitute.For<IProductLayerRepository>();

            productLayerRepo
                .Create(Arg.Any<ProductLayer>())
                .Returns(productLayer);

            // mock an error in the get happening
            _fixture.Freeze<IProductLayerStepConfigurationService>()
                .GetProductLayerStepConfigurationByProductLayerType(productLayerInputModel.ProductLayerType.Value)
                .Throws<Exception>();

            var productLayerService = GetProductLayerService(productLayerRepo);


            // act & assert
            await Assert.ThrowsAsync<Exception>(() => productLayerService.CreateNewProductLayerConfiguration(productLayerInputModel));

            // ensures we deleted, would throw an exception if call counts do not match
            productLayerRepo.Received(1).DeleteById(productLayer.ProductLayerId);
        }
    }

    public class TestGetAvailableExternalDatasets : ProductLayerServiceTests
    {
        [Fact]
        [Description("When passing in valid credentials, we need to ensure that the method confirms it's OK, as well as ensuring proper parameters are passed in")]
        public async void EnsureCorrectConnectionPassesBackTrue()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var s3Credentials = new S3ConnectionDetails
            {
                AccessKey = Guid.NewGuid().ToString(),
                SecretKey = Guid.NewGuid().ToString(),
                BucketName = Guid.NewGuid().ToString(),
                ServiceUrl = Guid.NewGuid().ToString()
            };

            _fixture.Freeze<IS3FileManager>()
                .Init(s3Credentials.ServiceUrl, s3Credentials.AccessKey, s3Credentials.SecretKey)
                .Returns(true);

            _fixture.Freeze<IS3FileManager>()
                .GetChildContainersAsync(s3Credentials.BucketName, null)
                .Returns(new[] { "One", "Two" });

            // act
            string[] result = await productLayerService.GetAvailableExternalDatasets(s3Credentials);

            // assert
            Assert.NotEmpty(result);
        }

        [Fact]
        [Description("When init fails, we should return an empty array")]
        public async void EnsureWrongInitConnectionReturnsFalse()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var s3Credentials = new S3ConnectionDetails
            {
                AccessKey = Guid.NewGuid().ToString(),
                SecretKey = Guid.NewGuid().ToString(),
                BucketName = Guid.NewGuid().ToString(),
                ServiceUrl = Guid.NewGuid().ToString()
            };

            _fixture.Freeze<IS3FileManager>()
                .Init(s3Credentials.ServiceUrl, s3Credentials.AccessKey, s3Credentials.SecretKey)
                .Returns(false);

            // act
            string[] result = await productLayerService.GetAvailableExternalDatasets(s3Credentials);

            // assert
            Assert.Empty(result);
        }

        [Fact]
        [Description("When container enumeration fails, we should return an empty array")]
        public async void EnsureWrongContainerEnumerationConnectionReturnsFalse()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var s3Credentials = new S3ConnectionDetails
            {
                AccessKey = Guid.NewGuid().ToString(),
                SecretKey = Guid.NewGuid().ToString(),
                BucketName = Guid.NewGuid().ToString(),
                ServiceUrl = Guid.NewGuid().ToString()
            };

            _fixture.Freeze<IS3FileManager>()
                .Init(s3Credentials.ServiceUrl, s3Credentials.AccessKey, s3Credentials.SecretKey)
                .Returns(true);

            _fixture.Freeze<IS3FileManager>()
                .GetChildContainersAsync(s3Credentials.BucketName, null)
                .Throws(new Exception());


            // act
            string[] result = await productLayerService.GetAvailableExternalDatasets(s3Credentials);

            // assert
            Assert.Empty(result);
        }
    }

    public class GetStepConfigurationsForProductLayer : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that when we retrieve the steps from the database, they're correctly formatted")]
        public async void EnsuresFormattedStep()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var config = new List<ProductLayerValidationStepConfiguration>
            {
                new()
                {
                    ProductLayerValidationStepConfigurationId = 1,
                    ProductLayerId = 10,
                    StepType = StepType.Automatic,
                    ValidationStep = Guid.NewGuid().ToString(),
                    StepOrder = 2,
                    ValidationStepDescription = Guid.NewGuid().ToString(),
                    AutomaticTaskArguments = "",
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    IsEnabled = true,
                    FailJobOnError = false
                },
                new()
                {
                    ProductLayerValidationStepConfigurationId = 2,
                    ProductLayerId = 10,
                    StepType = StepType.Manual,
                    ValidationStep = Guid.NewGuid().ToString(),
                    StepOrder = 1,
                    ValidationStepDescription = Guid.NewGuid().ToString(),
                    AutomaticTaskArguments = "",
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    IsEnabled = true,
                    FailJobOnError = false
                },
                new()
                {
                    ProductLayerValidationStepConfigurationId = 3,
                    ProductLayerId = 10,
                    StepType = StepType.Automatic,
                    ValidationStep = Guid.NewGuid().ToString(),
                    StepOrder = 3,
                    ValidationStepDescription = Guid.NewGuid().ToString(),
                    AutomaticTaskArguments = "",
                    AutomaticTaskName = Guid.NewGuid().ToString(),
                    IsEnabled = true,
                    FailJobOnError = false
                }
            };


            _fixture
                .Freeze<IProductLayerValidationStepRepository>()
                .GetProductLayerValidationStepConfigurationsByProductLayerId(10)
                .Returns(config);

            // act
            var results = await productLayerService.GetStepConfigurationsForProductLayer(10);

            // assert
            Assert.True(results.Length == 3);

            // ensure correctly orders
            Assert.True(results[0].StepOrder == 1);
            Assert.True(results[1].StepOrder == 2);
            Assert.True(results[2].StepOrder == 3);

            // ensure properties are correct
            int index = 0;
            foreach (var result in results.OrderBy(a => a.StepId))
            {
                Assert.Equal(config[index].StepOrder, result.StepOrder);
                Assert.Equal(config[index].ProductLayerValidationStepConfigurationId, result.StepId);
                Assert.Equal(config[index].IsEnabled, result.IsEnabled);
                Assert.Equal(config[index].ValidationStepDescription, result.Description);
                Assert.Equal(config[index].ValidationStep, result.Name);
                index++;
            }
        }
    }

    public class GetProductLayerDisplayForProductLayer : ProductLayerServiceTests
    {
        [Fact]
        [Description("Ensures that when converting a DAL POCO to a service entitiy, we format it correctly")]
        public void EnsureWeFormatBasicProductLayerDisplay()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var productLayerToValidate = GetProductLayerToValidate();

            // act
            var productLayerDisplay = productLayerService.GetProductLayerDisplayForProductLayer(productLayerToValidate, false, false);

            // assert
            Assert.Equal(ProductLayerType.CategoricalRaster, productLayerDisplay.ProductLayerType);
            Assert.False(productLayerDisplay.IsUsingInternalVseService);
            Assert.Equal(productLayerToValidate.FormattedProductLayerName, productLayerDisplay.DisplayName);
            Assert.Equal(0, productLayerDisplay.NumEnabledManualValidationSteps); // shouldn't have calced this, expect zero
            Assert.Equal(0, productLayerDisplay.NumEnabledAutomaticValidationSteps); // shouldn't have calced this, expect zero
            Assert.Equal(2, productLayerDisplay.Id);
            Assert.Empty(productLayerDisplay.Actions); // shouldn't have calced this, expect zero
        }

        [Fact]
        [Description("")]
        public void EnsureActionsPopulated()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var productLayerToValidate = GetProductLayerToValidate();

            // act
            var productLayerDisplay = productLayerService.GetProductLayerDisplayForProductLayer(productLayerToValidate, false, true);

            // assert
            Assert.Equal(2, productLayerDisplay.Actions.Count); //should be an edit action and a delete action
            Assert.Equal(1, productLayerDisplay.Actions.Count(a => a == ActionType.Edit)); //should be a single edit action
            Assert.Equal(1, productLayerDisplay.Actions.Count(a => a == ActionType.Delete)); //should be a single delete action
        }

        [Fact]
        [Description("")]
        public void EnsureCounts()
        {
            // arrange
            var productLayerService = GetProductLayerService();
            var productLayerToValidate = GetProductLayerToValidate();

            // act
            var productLayerDisplay = productLayerService.GetProductLayerDisplayForProductLayer(productLayerToValidate, true, false);

            // assert
            Assert.Equal(1, productLayerDisplay.NumEnabledAutomaticValidationSteps);
            Assert.Equal(2, productLayerDisplay.NumEnabledManualValidationSteps);
        }

        private static ProductLayer GetProductLayerToValidate()
        {
            var steps = new List<ProductLayerValidationStepConfiguration>
            {
                new() { ProductLayerValidationStepConfigurationId = 1, ProductLayerId = 2, StepType = StepType.Automatic, IsEnabled = true},
                new() { ProductLayerValidationStepConfigurationId = 2, ProductLayerId = 2, StepType = StepType.Automatic },
                new() { ProductLayerValidationStepConfigurationId = 3, ProductLayerId = 2, StepType = StepType.Manual, IsEnabled = true},
                new() { ProductLayerValidationStepConfigurationId = 4, ProductLayerId = 2, StepType = StepType.Manual, IsEnabled = true},
                new() { ProductLayerValidationStepConfigurationId = 5, ProductLayerId = 2, StepType = StepType.Manual }
            };

            var productLayerToValidate = new ProductLayer
            {
                Boundary = new Boundary
                {
                    Name = Guid.NewGuid().ToString(), BoundaryId = 1,
                    ProductLayers = new List<ProductLayer>(), VseFileId = 1
                },
                BoundaryId = 1,
                ExternalSecret = Guid.NewGuid().ToString(),
                ExternalFileEndpoint = Guid.NewGuid().ToString(),
                ExternalBucketName = Guid.NewGuid().ToString(),
                ProductLayerName = Guid.NewGuid().ToString(),
                ProductLayerId = 2,
                ProductLayerType = ProductLayerType.CategoricalRaster,
                ProductLayerDatasetPath = Guid.NewGuid().ToString(),
                IsUsingInternalVseService = false,
                ExternalAccessKeyId = Guid.NewGuid().ToString(),
                ProductLayerValidationStepConfigurations = steps,
                Years = "2021-2023"
            };
            return productLayerToValidate;
        }
    }
}
