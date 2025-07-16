using System.ComponentModel;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;
using EEA.CLMS.VSE.Core;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class AspNetUserRepositoryTests
{
    private readonly AspNetUserRepository _aspNetUserRepository;
    private readonly ApplicationUserTestManager _applicationUserTestManager;

    private AspNetUserRepositoryTests(DatabaseFixture fixture)
    {
        _aspNetUserRepository = new AspNetUserRepository(fixture.ApplicationDbContext);
        _applicationUserTestManager = new ApplicationUserTestManager(fixture);
    }

    public class CreateApplicationUser(DatabaseFixture fixture) : AspNetUserRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that we are able to successfully create a user in the repository")]
        public async Task Success()
        {
            // arrange
            var lockoutDate = DateTimeOffset.UtcNow;
            var uniqueIdForUser = Guid.NewGuid();

            // act
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            // assert
            _applicationUserTestManager.AssertUserValid(user, user.Id, uniqueIdForUser, lockoutDate.UtcDateTime);
        }

        [Fact]
        [Description("Ensures that we are able to successfully create an admin in the repository")]
        public async Task SuccessAdmin()
        {
            // arrange
            var lockoutDate = DateTimeOffset.UtcNow;
            var uniqueIdForUser = Guid.NewGuid();

            // act
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            // assert
            _applicationUserTestManager.AssertUserValid(user, user.Id, uniqueIdForUser, lockoutDate.UtcDateTime);
        }
    }

    public class GetAllApplicationUsers(DatabaseFixture fixture) : AspNetUserRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that we retrieve all users which were created, except those that are not marked as active")]
        public async Task EnsureNonActiveUsersNotReturned()
        {
            // arrange

            var userOne = await _applicationUserTestManager.CreateUser(DateTime.UtcNow, Guid.NewGuid());
            var userTwo = await _applicationUserTestManager.CreateUser(DateTime.UtcNow, Guid.NewGuid());
            var userThree = await _applicationUserTestManager.CreateUser(DateTime.UtcNow, Guid.NewGuid());
            var userFour = await _applicationUserTestManager.CreateUser(DateTime.UtcNow, Guid.NewGuid());
            var userFive = await _applicationUserTestManager.CreateUser(DateTime.UtcNow, Guid.NewGuid());

            // mark two users as inactive
            userThree.IsActive = false;
            userFive.IsActive = false;
            await _aspNetUserRepository.Update(userThree);
            await _aspNetUserRepository.Update(userFive);

            // act
            var users = await _aspNetUserRepository.GetAll();

            // assert
            Assert.True(users.Count() >= 3);
            Assert.Equal(1, users.Count(a => a.Id == userOne.Id));
            Assert.Equal(1, users.Count(a => a.Id == userTwo.Id));
            Assert.Equal(0, users.Count(a => a.Id == userThree.Id));
            Assert.Equal(1, users.Count(a => a.Id == userFour.Id));
            Assert.Equal(0, users.Count(a => a.Id == userFive.Id));
        }
    }

    public class DeleteApplicationUserById(DatabaseFixture fixture) : AspNetUserRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that we are able to successfully delete a user")]
        public async Task EnsuresKnownRecordDeleted()
        {
            // arrange
            var lockoutDate = DateTimeOffset.UtcNow;
            var uniqueIdForUser = Guid.NewGuid();
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            // act
            bool deleted = await _aspNetUserRepository.DeleteById(user.Id);
            var allUsers = await _aspNetUserRepository.GetAll();

            // assert
            _applicationUserTestManager.AssertUserValid(user, user.Id, uniqueIdForUser, lockoutDate.UtcDateTime);
            Assert.True(deleted);

            // ensures we were not able to get the user back from the DAL
            Assert.Empty(allUsers.Where(u => u.Id == user.Id));
        }

        [Fact]
        [Description("Ensures we gracefully report that a record was not deleted for a record not in the repository")]
        public async Task ReportNoDeletionOnMissingUser()
        {
            // arrange
            var uniqueIdForUser = Guid.NewGuid();

            // act
            bool deleted = await _aspNetUserRepository.DeleteById(uniqueIdForUser.ToString());

            // assert

            // DAL reports back that no record was deleted
            Assert.False(deleted);
        }
    }

    public class UpdateLastLoginByNormalisedUsername(DatabaseFixture fixture) : AspNetUserRepositoryTests(fixture)
    {
        [Fact]
        [Description("")]
        public async Task UpdateExistingUserSuccessful()
        {
            // arrange
            var lastLogin = DateTime.UtcNow.AddHours(-40);
            var user = await _applicationUserTestManager.CreateUser(DateTime.UtcNow, Guid.NewGuid());

            // act
            bool updated = await _aspNetUserRepository.UpdateLastLoginByNormalisedUsername(user.NormalizedUserName, lastLogin);

            // assert
            Assert.True(updated);
            var updatedUser = await _aspNetUserRepository.GetById(user.Id, true);

            Assert.Equal(lastLogin, updatedUser.LastLogin);
        }

        [Fact]
        [Description("Ensures we return false when we try to update a user which doesn't exist")]
        public async Task UpdateExistingUserShouldNotUpdate()
        {
            // arrange
            var lastLogin = DateTime.UtcNow.AddHours(-40);

            // act
            bool updated = await _aspNetUserRepository.UpdateLastLoginByNormalisedUsername(Guid.NewGuid().ToString(), lastLogin);

            // assert
            Assert.False(updated);
        }
    }

    public class GetById(DatabaseFixture fixture) : AspNetUserRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures we are able to get a valid user from the database")]
        public async Task RetrieveValidUser()
        {
            // arrange
            var lockoutDate = DateTime.UtcNow;
            var uniqueKeyForRecord = Guid.NewGuid();
            var user = await _applicationUserTestManager.CreateUser(lockoutDate, uniqueKeyForRecord);

            // act
            var retrieveUser = await _aspNetUserRepository.GetById(user.Id, false);

            // assert
            _applicationUserTestManager.AssertUserValid(retrieveUser, user.Id, uniqueKeyForRecord, lockoutDate);
        }

        [Fact]
        [Description("Ensures that if we are trying to retrieve a user that doesn't exist, we throw an exception when asking it to")]
        public async Task ShouldThrowOnNotFound()
        {
            // act and assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() =>
                _aspNetUserRepository.GetById(Guid.NewGuid().ToString(), true)
            );
        }

        [Fact]
        [Description("Ensures that if we are trying to retrieve a user that doesn't exist, we do not throw an exception when asking it to")]
        public async Task ShouldNotThrowOnNotFound()
        {
            // act
            var user = await _aspNetUserRepository.GetById(Guid.NewGuid().ToString(), false);

            // assert
            Assert.Null(user);
        }
    }

    public class Update(DatabaseFixture fixture) : AspNetUserRepositoryTests(fixture)
    {
        [Fact]
        [Description("")]
        public async Task ValidateUserUpdated()
        {
            // arrange
            var lockoutDate = DateTime.UtcNow;
            var updatedLockoutDate = DateTime.UtcNow.AddHours(1);

            var uniqueKeyForRecord = Guid.NewGuid();
            var user = await _applicationUserTestManager.CreateUser(lockoutDate, uniqueKeyForRecord);

            // update the unique key, to update string fields
            var updatedUniqueKeyForRecord = Guid.NewGuid();
            user.IsActive = false;
            user.UserName = $"UserName_{updatedUniqueKeyForRecord}";
            user.NormalizedUserName = $"NormalizedUserName_{updatedUniqueKeyForRecord}";
            user.Email = $"Email_{updatedUniqueKeyForRecord}";
            user.NormalizedEmail = $"NormalizedEmail_{updatedUniqueKeyForRecord}";
            user.LockoutEnd = updatedLockoutDate;

            // act
            var updatedUser = await _aspNetUserRepository.Update(user);

            // assert
            Assert.NotNull(updatedUser);
            Assert.False(updatedUser.IsActive);
            Assert.Equal($"UserName_{updatedUniqueKeyForRecord}", user.UserName);
            Assert.Equal($"NormalizedUserName_{updatedUniqueKeyForRecord}", user.NormalizedUserName);
            Assert.Equal($"Email_{updatedUniqueKeyForRecord}", user.Email);
            Assert.Equal($"NormalizedEmail_{updatedUniqueKeyForRecord}", user.NormalizedEmail);
            Assert.Equal(updatedLockoutDate, user.LockoutEnd.Value.UtcDateTime);
        }

        [Fact]
        [Description("")]
        public async Task AttemptToUpdateInvalidUser()
        {
            // arrange
            var localUserNotCreated = new AspNetUser();

            // act and assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() =>
                _aspNetUserRepository.Update(localUserNotCreated)
            );
        }
    }
}
