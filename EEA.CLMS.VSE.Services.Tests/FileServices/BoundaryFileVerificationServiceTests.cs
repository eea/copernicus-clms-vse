using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class BoundaryFileVerificationServiceTests
{
    private readonly Fixture _fixture;

    public BoundaryFileVerificationServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class IsFileValid : BoundaryFileVerificationServiceTests
    {
        [Fact]
        public async void EnsuresTrueWhenValid()
        {
            // arrange
            var boundaryFileVerificationService = new BoundaryFileVerificationService(_fixture.Create<IGeoPackageFileVerificationService>());

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.gpkg");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act
            bool result = await boundaryFileVerificationService.IsFileValid(file, 5000, new[] { "gpkg" });

            // assert
            Assert.True(result);
        }

        [Fact]
        public async void FailsWhenInvalidFilename()
        {
            // arrange
            var boundaryFileVerificationService = new BoundaryFileVerificationService(_fixture.Create<IGeoPackageFileVerificationService>());

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.pdf");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => boundaryFileVerificationService.IsFileValid(file, 5000, new[] { "gpkg" }));
        }

        [Fact]
        public async void FailsWhenInvalidFileLength()
        {
            // arrange
            var boundaryFileVerificationService = new BoundaryFileVerificationService(_fixture.Create<IGeoPackageFileVerificationService>());

            var file = _fixture.Freeze<IBrowserFile>();
            file.Name.Returns("test.gpkg");

            // file too large (101 MB in bytes)
            file.Size.Returns(101 * 1024 * 1024);

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => boundaryFileVerificationService.IsFileValid(file, 100, new[] { "gpkg" }));
        }

        [Fact]
        public async void FailsWhenGeoPackageValidationFails()
        {
            // arrange
            var geoPackageFileVerificationService = _fixture.Create<IGeoPackageFileVerificationService>();
            geoPackageFileVerificationService.IsValidGeoPackageAsync(Arg.Any<IBrowserFile>()).Returns(Task.FromResult("The GeoPackage file is corrupted or not a valid GeoPackage."));

            var boundaryFileVerificationService = new BoundaryFileVerificationService(geoPackageFileVerificationService);

            _fixture.Freeze<IBrowserFile>()
                .Name.Returns("test.gpkg");

            _fixture.Freeze<IBrowserFile>()
                .Size.Returns(1000);

            var file = _fixture.Create<IBrowserFile>();

            // act and assert
            await Assert.ThrowsAsync<FileInvalidException>(() => boundaryFileVerificationService.IsFileValid(file, 5000, new[] { "gpkg" }));
        }
    }
}
