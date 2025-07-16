using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class FileDownloaderServiceTests
{
    private readonly Fixture _fixture;

    public FileDownloaderServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class GetFileByFileId : FileDownloaderServiceTests
    {
        [Fact]
        [Description("Ensures we handle the file retrieval and database calls appropriately")]
        public async void RetrieveFileFromStorage()
        {
            // Arrange

            int expectedFileId = new Random().Next();
            var mockVseFile = _fixture.Create<VSEFile>();
            mockVseFile.VseFileId = expectedFileId;

            // mock the database call            
            var vseFileRepository = _fixture.Freeze<IVseFileRepository>();
            vseFileRepository.GetById(expectedFileId, true).Returns(mockVseFile);

            var outputStream = _fixture.Create<Stream>();
            var s3FileManager = _fixture.Create<IS3FileManager>();
            s3FileManager.GetFileAsync(Arg.Any<string>(), mockVseFile.InternalFilename).Returns(outputStream);

            var fileDownloaderService = new FileDownloaderService(s3FileManager, _fixture.Create<IS3FileConfigurationService>(), vseFileRepository);

            // Act
            var result = await fileDownloaderService.GetFileByFileId(expectedFileId);

            // assert
            Assert.Equal(outputStream, result);
        }
    }
}
