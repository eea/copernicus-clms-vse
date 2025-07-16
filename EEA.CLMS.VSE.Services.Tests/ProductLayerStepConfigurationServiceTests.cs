using System.ComponentModel;
using System.Text.Json;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.CustomExceptions;

namespace EEA.CLMS.VSE.Services.Tests;

public class ProductLayerStepConfigurationServiceTests
{
    private static readonly string TestDir = Directory.GetParent(Directory.GetCurrentDirectory()).Parent.FullName;

    public class GetProductLayerStepConfigurationByProductLayerType
    {
        [Fact]
        [Description("Ensures that the JSON provided for production datasets is value and is able to be parsed")]
        public void EnsureProductionConfigValid()
        {
            // arrange
            var service = new ProductLayerStepConfigurationService(new ProductLayerConfigurationParameters("./ProductLayerStepConfiguration.json"));

            // act
            service.GetProductLayerStepConfigurationByProductLayerType(ProductLayerType.CategoricalRaster);

            // assert

            // we would expect the service to have completed without throwing an exception
            // there are other tests which ensure the method is conducting each use case correctly
            Assert.True(true);
        }

        [Fact]
        [Description("Ensures that the service throws an error when invalid enums are supplied")]
        public void EnsureWeFailWhenInvalidProductLayerTypeSupplied()
        {
            // arrange
            var service = new ProductLayerStepConfigurationService(new ProductLayerConfigurationParameters($"{TestDir}/../Fixtures/InvalidProductLayerTypeInProductLayerStepConfiguration.json"));

            // act & assert

            Assert.ThrowsAsync<JsonException>(() => service.GetProductLayerStepConfigurationByProductLayerType(ProductLayerType.CategoricalRaster));
        }

        [Fact]
        [Description("Ensures that the service throws an error when no product layer is supplied (rather then it returning a default")]
        public void EnsureWeFailWhenMissingValueInJson()
        {
            // arrange
            var service = new ProductLayerStepConfigurationService(new ProductLayerConfigurationParameters($"{TestDir}/../Fixtures/MissingProductLayerTypeInProductLayerStepConfiguration.json"));

            // act & assert

            var e = Assert.ThrowsAsync<JsonException>(() => service.GetProductLayerStepConfigurationByProductLayerType(ProductLayerType.CategoricalRaster));
        }

        [Fact]
        [Description("Each Order attribute must be distinct")]
        public void EnsureWeFailWhenDuplicateOrderInSteps()
        {
            // arrange
            var service = new ProductLayerStepConfigurationService(new ProductLayerConfigurationParameters($"{TestDir}/../Fixtures/DuplicateStepsInProductLayerStepConfiguration.json"));

            // act & assert

            var e = Assert.ThrowsAsync<ProductLayerConfigurationInvalidException>(() => service.GetProductLayerStepConfigurationByProductLayerType(ProductLayerType.CategoricalRaster));
        }

        [Fact]
        [Description("Each Order attribute must be distinct")]
        public void EnsureWeFailWhenNoMatchingProductLayer()
        {
            // arrange
            var service = new ProductLayerStepConfigurationService(new ProductLayerConfigurationParameters($"{TestDir}/../Fixtures/DuplicateStepsInProductLayerStepConfiguration.json"));

            // act & assert

            var e = Assert.ThrowsAsync<ProductLayerConfigurationMissing>(() => service.GetProductLayerStepConfigurationByProductLayerType(ProductLayerType.ContinuousRaster));
        }
    }
}
