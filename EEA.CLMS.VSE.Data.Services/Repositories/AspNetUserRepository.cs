using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class AspNetUserRepository : IAspNetUserRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public AspNetUserRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<AspNetUser> Create(AspNetUser aspNetUser)
    {
        var user = _applicationDbContext.Users.Add(aspNetUser);

        await _applicationDbContext.SaveChangesAsync();

        return user.Entity;
    }

    public async Task<bool> DeleteById(string id)
    {
        var userToDelete = await _applicationDbContext
            .Users
            .FirstOrDefaultAsync(u => u.Id == id);

        if (userToDelete == null)
        {
            return false;
        }

        _applicationDbContext.Users.Remove(userToDelete);

        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<AspNetUser?> GetById(string id, bool throwOnNotFound)
    {
        var user = await _applicationDbContext
            .Users
            .FirstOrDefaultAsync(u => u.Id == id);

        if (throwOnNotFound && user == null)
        {
            throw new EntityNotFoundException(id);
        }

        return user;
    }

    public Task<List<AspNetUser>> GetAll()
    {
        return _applicationDbContext
            .Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.UserName)
            .ToListAsync();
    }

    public async Task<AspNetUser> Update(AspNetUser aspNetUser)
    {
        try
        {
            var user = _applicationDbContext.Users.Update(aspNetUser);

            await _applicationDbContext.SaveChangesAsync();

            return user.Entity;
        }

        catch (DbUpdateConcurrencyException) // Occurs when trying to update a record that doesn't exist
        {
            throw new EntityNotFoundException(aspNetUser.Id);
        }
    }

    public async Task<bool> UpdateLastLoginByNormalisedUsername(string normalisedUsername, DateTime lastLogin)
    {
        var userToUpdate = await _applicationDbContext
            .Users
            .FirstOrDefaultAsync(u => u.NormalizedUserName == normalisedUsername);

        if (userToUpdate == null)
        {
            return false;
        }

        userToUpdate.LastLogin = lastLogin;

        await _applicationDbContext.SaveChangesAsync();

        return true;
    }
}
