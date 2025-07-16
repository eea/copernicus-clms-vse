using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ValidationModuleRepository : IValidationModuleRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ValidationModuleRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<ValidationModule> Create(ValidationModule validationModule)
    {
        var createdModule = _applicationDbContext.ValidationModules.Add(validationModule);

        await _applicationDbContext.SaveChangesAsync();

        return createdModule.Entity;
    }

    public async Task<ValidationModule> GetValidationModuleById(int validationModuleId)
    {
        var module = await _applicationDbContext
            .ValidationModules
            .FirstOrDefaultAsync(a => a.ValidationModuleId == validationModuleId);

        if (module == null)
        {
            throw new EntityNotFoundException(validationModuleId.ToString());
        }

        return module;
    }

    public Task<List<ValidationModule>> GetAll()
    {
        return _applicationDbContext
            .ValidationModules.ToListAsync();
    }
}
