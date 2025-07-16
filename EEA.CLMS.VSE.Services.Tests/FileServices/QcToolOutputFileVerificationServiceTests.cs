using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class QcToolOutputFileVerificationServiceTests
{
    private readonly Fixture _fixture;

    public QcToolOutputFileVerificationServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class IsFileValid : QcToolOutputFileVerificationServiceTests
    {
        [Fact]
        public async void EnsuresTrueWhenValid()
        {
            // arrange
            var jsonFileVerificationService = _fixture.Create<IJsonFileVerificationService>();
            jsonFileVerificationService.IsValidJson(Arg.Any<IBrowserFile>()).Returns(Task.FromResult("The JSON file is valid."));

            var qcToolOutputFileVerificationService = new QcToolOutputFileVerificationService(jsonFileVerificationService);

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.json");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act
            bool result = await qcToolOutputFileVerificationService.IsFileValid(file, 5000, new[] { "json" });

            // assert
            Assert.True(result);
        }

        [Fact]
        public async void FailsWhenInvalidFilename()
        {
            // arrange
            var qcToolOutputFileVerificationService = new QcToolOutputFileVerificationService(_fixture.Create<IJsonFileVerificationService>());

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.pdf");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => qcToolOutputFileVerificationService.IsFileValid(file, 5000, new[] { "json" }));
        }

        [Fact]
        public async void FailsWhenInvalidFileLength()
        {
            // arrange
            var qcToolOutputFileVerificationService = new QcToolOutputFileVerificationService(_fixture.Create<IJsonFileVerificationService>());

            var file = _fixture.Freeze<IBrowserFile>();
            file.Name.Returns("test.json");

            // file too large (101 MB in bytes)
            file.Size.Returns(101 * 1024 * 1024);

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => qcToolOutputFileVerificationService.IsFileValid(file, 100, new[] { "json" }));
        }

        [Fact]
        public async void FailsWhenJsonValidationFails()
        {
            // arrange
            var jsonFileVerificationService = _fixture.Create<IJsonFileVerificationService>();
            jsonFileVerificationService.IsValidJson(Arg.Any<IBrowserFile>()).Returns(Task.FromResult("Invalid JSON structure"));

            var qcToolOutputFileVerificationService = new QcToolOutputFileVerificationService(jsonFileVerificationService);

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.json");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => qcToolOutputFileVerificationService.IsFileValid(file, 5000, new[] { "json" }));
        }
    }
}
