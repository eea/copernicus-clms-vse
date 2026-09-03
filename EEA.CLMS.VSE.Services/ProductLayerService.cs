using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;

namespace EEA.CLMS.VSE.Services;

public class ProductLayerService : IProductLayerService
{
    private readonly ILogger<ProductLayerService> _logger;
    private readonly IProductLayerRepository _productLayerRepository;
    private readonly IValidationDatasetRepository _validationDatasetRepository;
    private readonly IProductLayerValidationStepRepository _productLayerValidationStepRepository;
    private readonly IS3FileManager _internalS3FileManager;
    private readonly IS3FileManager _externalS3Manager;
    private readonly IS3FileConfigurationService _internalS3FileConfigurationService;
    private readonly IProductLayerStepConfigurationService _productLayerStepConfigurationService;
    private readonly IActivityService _activityService;

    public ProductLayerService(
        IProductLayerRepository productLayerRepository,
        IValidationDatasetRepository validationDatasetRepository,
        IS3FileManager s3FileManager,
        [FromKeyedServices(S3DatasetLocation.InternalProductLayerBucket)]
        IS3FileConfigurationService internalS3FileConfigurationService,
        IS3FileManager externals3Manager,
        ILogger<ProductLayerService> logger,
        IProductLayerStepConfigurationService productLayerStepConfigurationService,
        IProductLayerValidationStepRepository productLayerValidationStepRepository,
        IActivityService activityService)
    {
        _productLayerRepository = productLayerRepository;
        _validationDatasetRepository = validationDatasetRepository;
        _internalS3FileManager = s3FileManager;
        _internalS3FileConfigurationService = internalS3FileConfigurationService;
        _externalS3Manager = externals3Manager;
        _logger = logger;
        _productLayerStepConfigurationService = productLayerStepConfigurationService;
        _productLayerValidationStepRepository = productLayerValidationStepRepository;
        _activityService = activityService;

        if (string.IsNullOrEmpty(_internalS3FileConfigurationService.ServiceUrl))
        {
            _internalS3FileManager.Init(_internalS3FileConfigurationService.AwsRegion);
        }
        else
        {
            _internalS3FileManager.Init(
                _internalS3FileConfigurationService.ServiceUrl,
                _internalS3FileConfigurationService.AccessKey,
                _internalS3FileConfigurationService.SecretKey);
        }
    }

    public async Task<Dictionary<int, string>> GetAllProductLayerNameAndIds()
    {
        // get all product layers in the database
        var existingProductLayers = await _productLayerRepository.GetPageOfProductLayers(0, int.MaxValue);

        return existingProductLayers
            .OrderBy(a => a.ProductLayerName)
            .ThenBy(a => a.Years)
            .ToDictionary(
                x => x.ProductLayerId,
                x => x.FormattedProductLayerName
            );
    }

    public async Task<Dictionary<int, string>> GetProductLayerNameAndIdsNotAttachedToDataset()
    {
        // get all product layers in the database
        var existingProductLayers = await _productLayerRepository.GetPageOfProductLayers(0, int.MaxValue);
        var existingDatasets = await _validationDatasetRepository.GetPageOfValidationDatasets(0, int.MaxValue);
        var productIdsInUse = existingDatasets.Select(x => x.ProductLayerId).ToList();

        return existingProductLayers
            .Where(x => !productIdsInUse.Contains(x.ProductLayerId))
            .OrderBy(a => a.ProductLayerName)
            .ThenBy(a => a.Years)
            .ToDictionary(
                x => x.ProductLayerId,
                x => x.FormattedProductLayerName
            );
    }

    public async Task<PaginatedResult<ProductLayerDisplay>> GetPaginatedDisplayProductLayers(int pageNumber, int pageSize)
    {
        if (pageNumber == 0)
        {
            throw new ArgumentException("pageNumber is not zero indexed, pageNumber must be greater than zero");
        }

        // return a paged result from the database. The DAL expects a zero indexed item, so we decrement the pageNumber here
        var productLayers = await _productLayerRepository.GetPageOfProductLayers(pageNumber - 1, pageSize);
        int totals = await _productLayerRepository.GetCountOfAllProductLayers();

        var pagedResult = productLayers
            .Select(
                r => GetProductLayerDisplayForProductLayer(r, true, true)
            ).ToList();

        return new PaginatedResult<ProductLayerDisplay>
        {
            Items = pagedResult,
            PageSize = pageSize,
            CurrentPage = pageNumber,
            TotalItems = totals
        };
    }

    public async Task<ProductLayerDisplay> GetProductLayerById(int id)
    {
        var productLayer = await _productLayerRepository.GetById(id, true);

        return GetProductLayerDisplayForProductLayer(productLayer, true, false, true);
    }

    /// <summary>
    /// Gets the product layer type for the specified product layer.
    /// </summary>
    public async Task<ProductLayerType> GetProductLayerType(int productLayerId)
    {
        var productLayer = await _productLayerRepository.GetById(productLayerId, true);

        return productLayer.ProductLayerType;
    }

    public Task<string[]> GetAvailableInternalDatasets()
    {
        return _internalS3FileManager.GetChildContainersAsync(_internalS3FileConfigurationService.BucketName, null);
    }

    public async Task<ProductLayerValidationStepConfigurationDisplay[]> GetStepConfigurationsForProductLayer(int productLayerId)
    {
        var steps = await _productLayerValidationStepRepository.GetProductLayerValidationStepConfigurationsByProductLayerId(productLayerId);

        var results = new List<ProductLayerValidationStepConfigurationDisplay>();

        foreach (var step in steps)
        {
            results.Add(new ProductLayerValidationStepConfigurationDisplay
            {
                StepId = step.ProductLayerValidationStepConfigurationId,
                Description = step.ValidationStepDescription,
                Name = step.ValidationStep,
                IsEnabled = step.IsEnabled,
                Type = step.StepType,
                StepOrder = step.StepOrder,
                PreventDisable = step.PreventDisable
            });
        }

        return results
            .OrderBy(a => a.StepOrder)
            .ToArray();
    }

    public async Task<string[]> GetAvailableExternalDatasets(S3ConnectionDetails s3ConnectionDetails)
    {
        try
        {
            // init the s3 connection
            bool initResult = _externalS3Manager.Init(
                s3ConnectionDetails.ServiceUrl,
                s3ConnectionDetails.AccessKey,
                s3ConnectionDetails.SecretKey);

            if (!initResult)
            {
                throw new Exception("Could not init the connection");
            }

            // try to enumerate containers, failing to do this confirms an error
            var childContainers = await _externalS3Manager.GetChildContainersAsync(s3ConnectionDetails.BucketName, null);

            return childContainers;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unable to connect to external S3 whilst testing connection");

            // if anything went wrong, we return an empty array as we were unable to connect
            return [];
        }
    }

    public async Task<int> CreateNewProductLayerConfiguration(ProductLayerInputModel productLayerInputModel)
    {
        // create the product layer
        var newProductLayer = await _productLayerRepository.Create(new ProductLayer
        {
            ProductLayerType = productLayerInputModel.ProductLayerType.Value,
            BoundaryId = productLayerInputModel.BoundaryId.Value,
            ProductLayerName = productLayerInputModel.DisplayName,
            AssociatedProductSuite = productLayerInputModel.AssociatedProductSuite,
            AssociatedProduct = productLayerInputModel.AssociatedProduct,
            ProductLayerDatasetPath = productLayerInputModel.ProductLayerDatasetPath,
            ProductLayerVersionAndRevision = productLayerInputModel.ProductLayerVersionAndRevision,
            IsUsingInternalVseService = productLayerInputModel.IsUsingInternalVseService,
            ExternalSecret = productLayerInputModel.ExternalSecret,
            ExternalBucketName = productLayerInputModel.ExternalBucketName,
            ExternalFileEndpoint = productLayerInputModel.ExternalFileEndpoint,
            ExternalAccessKeyId = productLayerInputModel.ExternalAccessKeyId,
            Years = productLayerInputModel.EndYear == null ? productLayerInputModel.StartYear.Value.ToString() : $"{productLayerInputModel.StartYear}-{productLayerInputModel.EndYear}",
            IsProductLayerDataCompressed = productLayerInputModel.IsProductLayerDataCompressed,
            EstimatorMethod = productLayerInputModel.EstimatorMethod!.Value
        });

        try
        {
            // add all the steps which are in configuration to the product layer
            var steps = (await _productLayerStepConfigurationService.GetProductLayerStepConfigurationByProductLayerType(productLayerInputModel.ProductLayerType.Value)).ProductLayerSteps;
            await _productLayerValidationStepRepository.InsertProductLayerValidationStepsForProductLayer(newProductLayer.ProductLayerId, steps.ToArray());
        }
        catch (Exception e)
        {
            // log the error
            _logger.LogError("Unable to create new product layer", e);

            // if it failed, delete the newly created product layer as a rollback
            await _productLayerRepository.DeleteById(newProductLayer.ProductLayerId);
            throw;
        }

        return newProductLayer.ProductLayerId;
    }

    public async Task<int> UpdateProductLayerConfiguration(int productLayerId, string productLayerName, ProductLayerValidationStepConfigurationDisplay[] stepConfigurations)
    {
        int affectedRows = 0;

        // retrieve the existing product layers
        var existingSteps = await _productLayerValidationStepRepository.GetProductLayerValidationStepConfigurationsByProductLayerId(productLayerId);

        await _productLayerRepository.UpdateProductLayerName(productLayerId, productLayerName);

        bool changesToStepsRequired = false;

        foreach (var step in stepConfigurations)
        {
            var existingStep = existingSteps.First(s => s.ProductLayerValidationStepConfigurationId == step.StepId);
            if (existingStep.PreventDisable && !step.IsEnabled)
            {
                step.IsEnabled = true;
            }

            if (step.IsEnabled != existingStep.IsEnabled)
            {
                changesToStepsRequired = true;
                affectedRows++;
                existingStep.IsEnabled = step.IsEnabled;
                var activityType = step.IsEnabled ? ActivityType.StepEnabled : ActivityType.StepDisabled;
                await _activityService.CreateActivityForProductLayer(activityType, productLayerId, step.StepId);
            }
        }

        if (changesToStepsRequired)
        {
            // there are changes to be made to whether steps are enabled, so persist these
            await _productLayerValidationStepRepository.UpdateProductLayerValidationStepsForProductLayer(existingSteps);
        }

        return affectedRows;
    }

    public Task<bool> DeleteProductLayerConfiguration(int productLayerId)
    {
        return _productLayerRepository.DeleteById(productLayerId);
    }

    /// <summary>
    /// Returns a formatted ProductLayerDisplay based on a DAL POCO
    /// </summary>
    /// <param name="inputProductLayer"></param>
    /// <returns></returns>
    internal ProductLayerDisplay GetProductLayerDisplayForProductLayer(ProductLayer inputProductLayer, bool populateStepCount, bool populateActions, bool useOriginalName = false)
    {
        var productLayerDisplay = new ProductLayerDisplay
        {
            Id = inputProductLayer.ProductLayerId,
            ProductLayerType = inputProductLayer.ProductLayerType,
            DisplayName = useOriginalName ? inputProductLayer.ProductLayerName : inputProductLayer.FormattedProductLayerName,
            IsUsingInternalVseService = inputProductLayer.IsUsingInternalVseService,
            EstimatorMethod = inputProductLayer.EstimatorMethod
        };

        if (populateStepCount)
        {
            productLayerDisplay.NumEnabledAutomaticValidationSteps = inputProductLayer.ProductLayerValidationStepConfigurations.Count(s => s.StepType == StepType.Automatic && s.IsEnabled);
            productLayerDisplay.NumEnabledManualValidationSteps = inputProductLayer.ProductLayerValidationStepConfigurations.Count(s => s.StepType == StepType.Manual && s.IsEnabled);
        }

        if (populateActions)
        {
            productLayerDisplay.Actions = [ActionType.Edit];


            if (inputProductLayer.ValidationDataset == null)
            {
                productLayerDisplay.Actions.Add(ActionType.Delete);
            }
        }

        return productLayerDisplay;
    }
}
