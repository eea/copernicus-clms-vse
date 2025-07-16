using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class VseFileRepository : IVseFileRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public VseFileRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<VSEFile> Create(VSEFile file)
    {
        var createdFile = _applicationDbContext.VseFile.Add(file);

        await _applicationDbContext.SaveChangesAsync();

        return createdFile.Entity;
    }

    public async Task<bool> DeleteById(int id)
    {
        var fileToDelete = await _applicationDbContext
            .VseFile
            .FirstOrDefaultAsync(f => f.VseFileId == id);

        if (fileToDelete == null)
        {
            return false;
        }

        _applicationDbContext.VseFile.Remove(fileToDelete);

        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<VSEFile?> GetById(int id, bool throwOnNotFound)
    {
        var file = await _applicationDbContext
            .VseFile
            .FirstOrDefaultAsync(f => f.VseFileId == id);

        if (throwOnNotFound && file == null)
        {
            throw new EntityNotFoundException(id.ToString());
        }

        return file;
    }
}
