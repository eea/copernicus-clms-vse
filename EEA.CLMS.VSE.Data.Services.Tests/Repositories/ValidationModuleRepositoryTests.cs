using System.ComponentModel;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ValidationModuleRepositoryTests
{
    private readonly ValidationModuleRepository _validationModuleRepository;

    private ValidationModuleRepositoryTests(DatabaseFixture fixture)
    {
        _validationModuleRepository = new ValidationModuleRepository(fixture.ApplicationDbContext);
    }

    public class GetValidationModuleById(DatabaseFixture fixture) : ValidationModuleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures we are able to get an entity by an expected PK")]
        public async void Success()
        {
            // arrange
            var existingModules = await _validationModuleRepository.GetAll();
            var validationModule1 = new ValidationModule { Version = existingModules.Count() + 1, Hash = Guid.NewGuid().ToString(), CreatedOn = DateTime.UtcNow };
            validationModule1 = await _validationModuleRepository.Create(validationModule1);

            // act
            var module = await _validationModuleRepository.GetValidationModuleById(validationModule1.ValidationModuleId);

            // assert
            Assert.NotNull(module);
            Assert.Equal(validationModule1.Version, module.Version);
            Assert.Equal(validationModule1.CreatedOn, module.CreatedOn);
            Assert.Equal(validationModule1.Hash, module.Hash);
        }

        [Fact]
        [Description("Ensures we throw the correct exception when not found")]
        public async void EnsureThrows()
        {
            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _validationModuleRepository.GetValidationModuleById(int.MaxValue));
        }
    }

    public class GetAllValidationModuleTests(DatabaseFixture fixture) : ValidationModuleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that all activities are successfully retrieved")]
        public async Task Success()
        {
            // arrange
            var existingModules = await _validationModuleRepository.GetAll();
            var validationModule1 = new ValidationModule { Version = existingModules.Count() + 1, Hash = Guid.NewGuid().ToString(), CreatedOn = DateTime.UtcNow };
            validationModule1 = await _validationModuleRepository.Create(validationModule1);
            var validationModule2 = new ValidationModule { Version = existingModules.Count() + 2, Hash = Guid.NewGuid().ToString(), CreatedOn = DateTime.UtcNow };
            validationModule2 = await _validationModuleRepository.Create(validationModule2);

            // act
            var retrievedModules = await _validationModuleRepository.GetAll();

            // assert
            Assert.NotNull(retrievedModules);
            Assert.Contains(validationModule1, retrievedModules);
            Assert.Contains(validationModule2, retrievedModules);
            Assert.True(retrievedModules.Count() == existingModules.Count + 2);
        }
    }
}
