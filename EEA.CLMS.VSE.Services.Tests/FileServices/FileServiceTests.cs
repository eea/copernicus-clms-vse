using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class FileServiceTests
{
    private readonly Fixture _fixture;
    private readonly IVseFileRepository _vseFileRepository;
    private readonly FileService _fileService;

    public FileServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
        _vseFileRepository = _fixture.Freeze<IVseFileRepository>();
        _fileService = _fixture.Create<FileService>();
    }
    public class GetFileDisplayForFileReturnsNewFileDisplay : FileServiceTests
    {
        [Fact]
        public async void GetFileDisplayForFileIdSuccess()
        {
            //Arrange
            var vseFile = new VSEFile();
            vseFile.VseFileId = 1;
            vseFile.FileType = FileType.BlindValidation;
            vseFile.DisplayName = "TestDisplayname";
             _vseFileRepository.GetById(vseFile.VseFileId, true).Returns(vseFile);

            //Act
            var result = await _fileService.GetFileDisplayForFileId(vseFile.VseFileId);

            //Assert
            Assert.Equal(vseFile.VseFileId, result.VseFileId);
            Assert.Equal(vseFile.FileType, result.FileType);
            Assert.Equal(vseFile.DisplayName, result.DisplayName);
        }

        [Fact]
        public void GetFileDisplayForFileSuccess()
        {
            //Arrange
            var vseFile = new VSEFile();
            vseFile.VseFileId = 1;
            vseFile.FileType = FileType.BlindValidation;
            vseFile.DisplayName = "TestDisplayname";

            //Act
            var result = _fileService.GetFileDisplayForFile(vseFile);

            //Assert
            Assert.Equal(vseFile.VseFileId, result.VseFileId);
            Assert.Equal(vseFile.FileType, result.FileType);
            Assert.Equal(vseFile.DisplayName, result.DisplayName);
        }
    }
}
