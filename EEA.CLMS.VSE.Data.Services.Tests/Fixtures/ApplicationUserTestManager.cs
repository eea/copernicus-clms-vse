using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Core;

namespace EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

public class ApplicationUserTestManager
{
    private readonly AspNetUserRepository _aspNetUserRepository;

    public ApplicationUserTestManager(DatabaseFixture fixture)
    {
        _aspNetUserRepository = new AspNetUserRepository(fixture.ApplicationDbContext);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new user
    /// </summary>
    /// <param name="lockoutDate"></param>
    /// <returns></returns>
    public async Task<AspNetUser> CreateUser(DateTime lockoutDate, Guid uniqueKeyForRecord)
    {
        var user = new AspNetUser
        {
            Id = Guid.NewGuid().ToString(),
            AccessFailedCount = 0,
            ConcurrencyStamp = $"concurrencyStamp_{uniqueKeyForRecord}",
            LockoutEnabled = false,
            LockoutEnd = lockoutDate,
            Email = $"email_{uniqueKeyForRecord}",
            EmailConfirmed = true,
            NormalizedEmail = $"normalisedEmail_{uniqueKeyForRecord}",
            NormalizedUserName = $"normalisedUsername_{uniqueKeyForRecord}",
            Name = $"name_{uniqueKeyForRecord}",
            LastLogin = lockoutDate, // reuse the lockout date here
            UserName = $"username_{uniqueKeyForRecord}",
            IsActive = true,
            PhoneNumberConfirmed = true,
            PhoneNumber = $"phoneNumber_{uniqueKeyForRecord}",
            PasswordHash = $"passwordHash_{uniqueKeyForRecord}",
            SecurityStamp = $"securityStamp_{uniqueKeyForRecord}",
            TwoFactorEnabled = true
        };

        return await _aspNetUserRepository.Create(user);
    }

    /// <summary>
    /// Used by all test methods to ensure that we're correctly returning and mapping the return object as expected
    /// </summary>
    /// <param name="retrievedUser"></param>
    /// <param name="expectedUserId"></param>
    /// <param name="uniqueKeyForRecord"></param>
    /// <param name="lockoutDate"></param>
    public void AssertUserValid(AspNetUser? retrievedUser, string expectedUserId, Guid uniqueKeyForRecord, DateTime lockoutDate)
    {
        Assert.NotNull(retrievedUser);

        // ensure all the fields were retrieve correctly and mapped by the service
        Assert.Equal(expectedUserId, retrievedUser.Id);
        Assert.Equal($"username_{uniqueKeyForRecord}", retrievedUser.UserName);
        Assert.Equal($"normalisedUsername_{uniqueKeyForRecord}", retrievedUser.NormalizedUserName);
        Assert.Equal($"email_{uniqueKeyForRecord}", retrievedUser.Email);
        Assert.Equal($"normalisedEmail_{uniqueKeyForRecord}", retrievedUser.NormalizedEmail);
        Assert.True(retrievedUser.EmailConfirmed);
        Assert.Equal($"passwordHash_{uniqueKeyForRecord}", retrievedUser.PasswordHash);
        Assert.Equal($"securityStamp_{uniqueKeyForRecord}", retrievedUser.SecurityStamp);
        Assert.Equal($"concurrencyStamp_{uniqueKeyForRecord}", retrievedUser.ConcurrencyStamp);
        Assert.Equal($"phoneNumber_{uniqueKeyForRecord}", retrievedUser.PhoneNumber);
        Assert.Equal($"name_{uniqueKeyForRecord}", retrievedUser.Name);
        Assert.True(retrievedUser.PhoneNumberConfirmed);
        Assert.True(retrievedUser.TwoFactorEnabled);
        Assert.Equal(lockoutDate.ToString("u"), retrievedUser.LockoutEnd?.ToString("u"));
        Assert.Equal(lockoutDate.ToString("u"), retrievedUser.LastLogin?.ToString("u"));
        Assert.False(retrievedUser.LockoutEnabled);
        Assert.Equal(0, retrievedUser.AccessFailedCount);
        Assert.True(retrievedUser.IsActive);
    }
}
