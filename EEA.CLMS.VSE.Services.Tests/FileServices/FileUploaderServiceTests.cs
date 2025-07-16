using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Core.Services.FileServices;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class FileUploaderServiceTests
{
    private readonly Fixture _fixture;

    public FileUploaderServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class ValidateFile : FileUploaderServiceTests
    {
        [Fact]
        [Description("Ensures we handle the file upload and database calls appropriately")]
        public async void UploadFileToStorage()
        {
            // arrange

            int expectedFileId = new Random().Next();

            // mock the database call
            _fixture.Freeze<IVseFileRepository>()
                .Create(Arg.Any<VSEFile>())
                .Returns(new VSEFile { VseFileId = expectedFileId }); // ensure we pass back the right ID

            // mock a file
            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.gpkg");
            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);


            var fileUploaderService = new FileUploaderService(
                _fixture.Create<IS3FileManager>(),
                _fixture.Create<IS3FileConfigurationService>(),
                _fixture.Create<IVseFileRepository>(),
                _fixture.Create<IUserService>(),
                _fixture.Create<IServiceProvider>()
            );


            var file = _fixture.Create<IBrowserFile>();

            // act
            int result = await fileUploaderService.UploadFileToStorage(file, FileType.Boundary, new CancellationToken());

            // assert

            // we expect the file created to match that in the one from the database
            Assert.Equal(expectedFileId, result);
        }
    }
}
