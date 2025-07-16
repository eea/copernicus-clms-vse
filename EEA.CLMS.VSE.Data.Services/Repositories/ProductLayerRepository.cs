using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ProductLayerRepository : IProductLayerRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ProductLayerRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<ProductLayer> Create(ProductLayer productLayer)
    {
        var createdProductLayer = _applicationDbContext.ProductLayers.Add(productLayer);

        await _applicationDbContext.SaveChangesAsync();

        return createdProductLayer.Entity;
    }

    public async Task<bool> DeleteById(int id)
    {
        // Get the product layer and include related step configurations
        var productLayerToDelete = await _applicationDbContext
            .ProductLayers
            .Include(pl => pl.ProductLayerValidationStepConfigurations)
            .FirstOrDefaultAsync(p => p.ProductLayerId == id);

        if (productLayerToDelete == null)
        {
            return false;
        }

        // Collect IDs of ProductLayerValidationStepConfigurations for deletion
        var stepConfigIds = productLayerToDelete.ProductLayerValidationStepConfigurations
            .Select(c => c.ProductLayerValidationStepConfigurationId)
            .ToList();

        // Delete associated activities with the ProductLayerId or any related ProductLayerValidationStepConfigurationId
        var activitiesToDelete = await _applicationDbContext
            .Activities
            .Where(a => a.ProductLayerId == id || (a.ProductLayerValidationStepConfigurationId.HasValue && stepConfigIds.Contains(a.ProductLayerValidationStepConfigurationId.Value)))
            .ToListAsync();

        if (activitiesToDelete.Any())
        {
            _applicationDbContext.Activities.RemoveRange(activitiesToDelete);
        }

        // Delete associated ProductLayerValidationStepConfigurations
        if (productLayerToDelete.ProductLayerValidationStepConfigurations.Any())
        {
            _applicationDbContext.ProductLayerValidationStepConfigurations.RemoveRange(productLayerToDelete.ProductLayerValidationStepConfigurations);
        }

        // Delete the product layer itself
        _applicationDbContext.ProductLayers.Remove(productLayerToDelete);

        // Save changes to the database
        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<ProductLayer?> GetById(int id, bool throwOnNotFound)
    {
        var productLayer = await _applicationDbContext
            .ProductLayers
            .FirstOrDefaultAsync(p => p.ProductLayerId == id);

        if (throwOnNotFound && productLayer == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        return productLayer;
    }

    public async Task<ProductLayer> UpdateProductLayerName(int productLayerId, string newName)
    {
        var existingProductLayer = await _applicationDbContext.ProductLayers.FirstOrDefaultAsync(p => p.ProductLayerId == productLayerId);
        if (existingProductLayer == null)
        {
            throw new EntityNotFoundException(productLayerId.ToString());
        }

        existingProductLayer.ProductLayerName = newName;
        _applicationDbContext.ProductLayers.Update(existingProductLayer);
        await _applicationDbContext.SaveChangesAsync();

        return existingProductLayer;
    }

    public Task<List<ProductLayer>> GetPageOfProductLayers(int pageIndex, int pageSize)
    {
        return _applicationDbContext
            .ProductLayers
            .Include(p => p.ProductLayerValidationStepConfigurations)
            .Include(v => v.ValidationDataset)
            .OrderBy(p => p.ProductLayerName)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public Task<int> GetCountOfAllProductLayers()
    {
        // returns a total count of all product layers in the database, as there's no soft deletion of product layers
        return _applicationDbContext.ProductLayers.CountAsync();
    }
}
