using AutoFixture.AutoNSubstitute;
using AutoFixture;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class ValidationDatasetFileVerificationServiceTests
{
    protected readonly Fixture _fixture;
    protected readonly ValidationDatasetFileVerificationService _service;
    protected readonly IGeoPackageFileVerificationService _geoPackageService;
    protected readonly IBrowserFile _file;

    protected ValidationDatasetFileVerificationServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());

        _geoPackageService = Substitute.For<IGeoPackageFileVerificationService>();
        _service = new ValidationDatasetFileVerificationService(_geoPackageService);

        _file = Substitute.For<IBrowserFile>();
    }

    public class IsFileValidTests : ValidationDatasetFileVerificationServiceTests
    {
        [Fact]
        public async Task EnsureErrorMessageReturnedWhenFileIsIncorrectType()
        {
            // Arrange
            var allowedFileTypes = new[] { "gpkg" };
            _file.Name.Returns("invalid_file.txt");

            // Act & Assert
            var exception = await Assert.ThrowsAsync<FileInvalidException>(() => _service.IsFileValid(_file, 10, allowedFileTypes));

            // Ensure the correct error is returned for invalid file type
            Assert.Equal("File is not in an allowed format. Allowed formats are: gpkg", exception.Message);
        }

        [Fact]
        public async Task EnsureErrorMessageReturnedWhenFileExceedsMaxSize()
        {
            // Arrange
            var allowedFileTypes = new[] { "gpkg" };
            _file.Name.Returns("valid_file.gpkg");
            _file.Size.Returns(11 * 1024 * 1024); // 11 MB file size which exceeds the 10MB limit

            // Act & Assert
            var exception = await Assert.ThrowsAsync<FileInvalidException>(() => _service.IsFileValid(_file, 10, allowedFileTypes));

            // Ensure the correct error is returned for file size exceeding limit
            Assert.Equal("File size cannot exceed 10MB", exception.Message);
        }

        [Fact]
        public async Task EnsureGeoPackageValidationCalledWithSingleLayerCheckDisabled()
        {
            // Arrange
            var allowedFileTypes = new[] { "gpkg" };
            _file.Name.Returns("valid_file.gpkg");
            _file.Size.Returns(5 * 1024 * 1024);

            _geoPackageService.IsValidGeoPackageAsync(_file, false).Returns("The GeoPackage is valid.");

            // Act
            var result = await _service.IsFileValid(_file, 10, allowedFileTypes);

            // Assert
            Assert.True(result);
            // Verify that IsValidGeoPackageAsync was called with checkForSingleLayer = false
            await _geoPackageService.Received(1).IsValidGeoPackageAsync(_file, false);
        }

        [Fact]
        public async Task EnsureGeoPackageValidationFailsWithErrorMessage()
        {
            // Arrange
            var allowedFileTypes = new[] { "gpkg" };
            _file.Name.Returns("valid_file.gpkg");
            _file.Size.Returns(5 * 1024 * 1024);

            _geoPackageService.IsValidGeoPackageAsync(_file, false).Returns("The GeoPackage file is corrupted or not a valid GeoPackage.");

            // Act & Assert
            var exception = await Assert.ThrowsAsync<FileInvalidException>(() => _service.IsFileValid(_file, 10, allowedFileTypes));
            Assert.Equal("GeoPackage validation failed: The GeoPackage file is corrupted or not a valid GeoPackage.", exception.Message);
        }
    }

}