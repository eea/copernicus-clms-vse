using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class BoundaryRepository : IBoundaryRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public BoundaryRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<Boundary> Create(Boundary boundary)
    {
        var createdBoundary = _applicationDbContext.Boundaries.Add(boundary);

        await _applicationDbContext.SaveChangesAsync();

        return createdBoundary.Entity;
    }

    public async Task<bool> DeleteById(int id)
    {
        var boundaryToDelete = await _applicationDbContext
            .Boundaries
            .FirstOrDefaultAsync(b => b.BoundaryId == id);

        if (boundaryToDelete == null)
        {
            return false;
        }

        _applicationDbContext.Boundaries.Remove(boundaryToDelete);

        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<Boundary?> GetById(int id, bool throwOnNotFound)
    {
        var boundary = await _applicationDbContext
            .Boundaries
            .FirstOrDefaultAsync(b => b.BoundaryId == id);

        if (throwOnNotFound && boundary == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        return boundary;
    }

    public Task<List<Boundary>> GetAllBoundaries()
    {
        return _applicationDbContext.Boundaries.ToListAsync();
    }

    public Task<bool> IsAssociatedWithProductLayer(int boundaryId)
    {
        return _applicationDbContext.ProductLayers.AnyAsync(p => p.BoundaryId == boundaryId);
    }

    public Task<bool> NameExists(string name)
    {
        var lowerCaseName = name.ToLower();
        return _applicationDbContext.Boundaries
            .AnyAsync(b => b.Name.ToLower() == lowerCaseName);
    }
}
