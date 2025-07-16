using System.ComponentModel;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class VseFileRepositoryTests
{
    private readonly VseFileRepository _vseFileRepository;
    private readonly ApplicationUserTestManager _applicationUserTestManager;

    private VseFileRepositoryTests(DatabaseFixture fixture)
    {
        _vseFileRepository = new VseFileRepository(fixture.ApplicationDbContext);
        _applicationUserTestManager = new ApplicationUserTestManager(fixture);
    }

    public class Create(DatabaseFixture fixture) : VseFileRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that we are able to successfully create a file in the repository")]
        public async Task Success()
        {
            // arrange
            var uploadDate = DateTimeOffset.UtcNow;
            var lockoutDate = DateTimeOffset.UtcNow;
            var uniqueIdForUser = Guid.NewGuid();
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            // act
            var file = await _vseFileRepository.Create(new VSEFile
            {
                DisplayName = "test",
                FileType = FileType.ExtractedBlindValidation,
                InternalFilename = "internal_test",
                UploadedAt = uploadDate.UtcDateTime,
                UserId = user.Id
            });

            var file2 = await _vseFileRepository.Create(new VSEFile
            {
                DisplayName = "test2",
                FileType = FileType.ExtractedBlindValidation,
                InternalFilename = "internal_test2",
                UploadedAt = uploadDate.UtcDateTime,
                UserId = user.Id
            });


            // assert
            var retrievedFile = await _vseFileRepository.GetById(file.VseFileId, false);

            Assert.NotNull(retrievedFile);
            Assert.True(retrievedFile.VseFileId > 0);
            Assert.Equal("test", retrievedFile.DisplayName);
            Assert.Equal("internal_test", retrievedFile.InternalFilename);
            Assert.Equal(uploadDate, retrievedFile.UploadedAt);
            Assert.Equal(FileType.ExtractedBlindValidation, retrievedFile.FileType);
            Assert.Equal(user.Id, retrievedFile.UserId);
        }
    }

    public class Delete(DatabaseFixture fixture) : VseFileRepositoryTests(fixture)
    {
        [Fact]
        [Description("Tests to ensure we are able to delete files")]
        public async Task Success()
        {
            // arrange
            var uploadDate = DateTimeOffset.UtcNow;
            var lockoutDate = DateTimeOffset.UtcNow;
            var uniqueIdForUser = Guid.NewGuid();
            var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

            var file = await _vseFileRepository.Create(new VSEFile
            {
                DisplayName = "test",
                FileType = FileType.ExtractedBlindValidation,
                InternalFilename = "internal_test",
                UploadedAt = uploadDate.UtcDateTime,
                UserId = user.Id
            });

            // act
            bool result = await _vseFileRepository.DeleteById(file.VseFileId);

            // assert

            Assert.True(result);

            // ensure it's no longer in the database
            var retrievedFile = await _vseFileRepository.GetById(file.VseFileId, false);
            Assert.Null(retrievedFile);
        }

        [Fact]
        [Description("Ensures that we do not throw when trying to find an invalid file with the appropriate param")]
        public async Task HandleMissingWithNoException()
        {
            // arrange

            // act
            bool result = await _vseFileRepository.DeleteById(int.MaxValue);

            // assert
            Assert.False(result);
        }
    }

    public class Get(DatabaseFixture fixture) : VseFileRepositoryTests(fixture)
    {
        [Fact]
        [Description("Tests to ensure we handle trying to get a null file without error")]
        public async Task HandleMissingWithNoException()
        {
            // arrange

            // act
            var file = await _vseFileRepository.GetById(int.MaxValue, false);

            // assert
            Assert.Null(file);
        }

        [Fact]
        [Description("Tests to ensure we handle trying to get a null file with a specific exception")]
        public async Task HandleMissingWithException()
        {
            // arrange

            // act & assert
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _vseFileRepository.GetById(int.MaxValue, true));
        }
    }
}
