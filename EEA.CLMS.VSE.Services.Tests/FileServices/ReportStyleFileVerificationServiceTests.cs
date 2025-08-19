using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class ReportStyleFileVerificationServiceTests
{
    private readonly Fixture _fixture;

    public ReportStyleFileVerificationServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class IsFileValid : ReportStyleFileVerificationServiceTests
    {
        [Fact]
        public async void EnsuresTrueWhenValid()
        {
            // arrange
            var ReportStyleFileVerificationService = new ReportStyleFileVerificationService();

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.dotx");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act
            bool result = await ReportStyleFileVerificationService.IsFileValid(file, 5000, new[] { "dotx" });

            // assert
            Assert.True(result);
        }

        [Fact]
        public async void FailsWhenInvalidFilename()
        {
            // arrange
            var ReportStyleFileVerificationService = new ReportStyleFileVerificationService();

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.pdf");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => ReportStyleFileVerificationService.IsFileValid(file, 5000, new[] { "dotx" }));
        }

        [Fact]
        public async void FailsWhenInvalidFileLength()
        {
            // arrange
            var ReportStyleFileVerificationService = new ReportStyleFileVerificationService();

            var file = _fixture.Freeze<IBrowserFile>();
            file.Name.Returns("test.dotx");

            // file too large (101 MB in bytes)
            file.Size.Returns(101 * 1024 * 1024);

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => ReportStyleFileVerificationService.IsFileValid(file, 100, new[] { "dotx" }));
        }
    }
}
