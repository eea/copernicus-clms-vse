using System.Data.SQLite;
using AutoFixture.AutoNSubstitute;
using AutoFixture;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;
using NetTopologySuite.IO;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

/// <summary>
/// A mixture of unit and integration tests for testing the GeoPackageFileService methods.
/// The integration tests use pre-made GeoPackages that are either valid or invalid for a specific reason.
/// </summary>
public class GeoPackageFileServiceTests
{
    private readonly Fixture _fixture;
    private readonly IGeoPackageFileVerificationService _service;
    private readonly GeoPackageFileVerificationService _concreteService;
    private readonly IBrowserFile _file;

    protected GeoPackageFileServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());

        _service = _fixture.Create<GeoPackageFileVerificationService>();

        // Need a concrete service for testing internal functions
        _concreteService = _fixture.Create<GeoPackageFileVerificationService>();

        _file = Substitute.For<IBrowserFile>();
    }

    /// <summary>
    /// Constructs the full path to a test GeoPackage located in the TestData directory within the output directory.
    /// The test files should be set to "Build Action: Content" and "Copy to Output Directory: Copy if newer"
    /// to ensure they are available in the output directory during test execution.
    /// </summary>
    /// <param name="fileName">The name of the test file.</param>
    /// <returns>The full path to the test file in the output directory.</returns>
    private string GetTestFilePath(string fileName)
    {
        var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var projectDirectory = Directory.GetParent(baseDirectory).Parent.Parent.Parent.FullName;
        var testFilesDirectory = Path.Combine(projectDirectory, "TestData", "TestGpkgs");
        return Path.Combine(testFilesDirectory, fileName);
    }

    /// <summary>
    /// Sets up a mock IBrowserFile to return a stream for the specified file path.
    /// This simulates reading a file uploaded via a browser.
    /// </summary>
    /// <param name="filePath">The path to the file to be read by the mock.</param>
    /// <returns>A mock IBrowserFile instance.</returns>
    private IBrowserFile SetupMockBrowserFile(string filePath)
    {
        var mockFile = Substitute.For<IBrowserFile>();

        // Ensure the file has the correct extension
        mockFile.Name.Returns(Path.GetFileName(filePath));

        // Set the file size
        mockFile.Size.Returns(new FileInfo(filePath).Length);

        mockFile.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>())
            .Returns(_ => File.OpenRead(filePath));
        return mockFile;
    }

    public class IsValidGeoPackageAsyncTests : GeoPackageFileServiceTests
    {
        [Fact]
        public async Task EnsureErrorMessageReturnedWhenFileIsNull()
        {
            // Arrange
            _file.Name.Returns((string)null);

            // Act
            var result = await _service.IsValidGeoPackageAsync(_file);

            // Assert
            Assert.Equal("File is either null or not a .gpkg file.", result);
        }

        [Fact]
        public async Task EnsureErrorMessageReturnedWhenFileIsIncorrectType()
        {
            // Arrange
            _file.Name.Returns("this_is_not_a_gpkg.txt");

            // Act
            var result = await _service.IsValidGeoPackageAsync(_file);

            // Assert
            Assert.Equal("File is either null or not a .gpkg file.", result);
        }

        [Fact]
        public async Task EnsureValidGeoPackageReturnsExpectedString()
        {
            // Arrange
            var validFilePath = GetTestFilePath("eea38_validation_areas_SELECTION_CLC_v1 - VALID DATASET.gpkg");
            var mockFile = SetupMockBrowserFile(validFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile);

            // Assert
            Assert.Equal("The GeoPackage is valid.", result);
        }

        [Fact]
        public async Task EnsureCorruptedGeoPackageReturnsErrorMessage()
        {
            // Arrange
            var corruptedFilePath = GetTestFilePath("INVALID_CORRUPT_DATA.gpkg");
            var mockFile = SetupMockBrowserFile(corruptedFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile);

            // Assert
            Assert.Equal("The GeoPackage file is corrupted or not a valid GeoPackage.", result);
        }

        [Fact]
        public async Task EnsureGeoPackageWithMultipleLayersReturnsErrorMessage()
        {
            // Arrange
            var multipleLayersFilePath = GetTestFilePath("INVALID_MORE_THAN_ONE_LAYER.gpkg");
            var mockFile = SetupMockBrowserFile(multipleLayersFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile);

            // Assert
            Assert.Equal("The GeoPackage does not contain exactly one layer.", result);
        }

        [Fact]
        public async Task EnsureEmptyGeoPackageReturnsErrorMessage()
        {
            // Arrange
            var emptyFilePath = GetTestFilePath("INVALID_NO_FEATURES.gpkg");
            var mockFile = SetupMockBrowserFile(emptyFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile);

            // Assert
            Assert.Equal("The GeoPackage is empty (contains no rows).", result);
        }

        [Fact]
        public async Task EnsureGeoPackageWithInvalidGeometriesReturnsErrorMessage()
        {
            // Arrange
            var invalidGeometriesFilePath = GetTestFilePath("INVALID_GEOMETRY.gpkg");
            var mockFile = SetupMockBrowserFile(invalidGeometriesFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile);

            // Assert
            Assert.Equal("The GeoPackage contains invalid geometries (e.g., self-intersecting geometries).", result);
        }

        [Fact]
        public async Task EnsureGeoPackageWithInvalidSrsReturnsErrorMessage()
        {
            // Arrange
            var invalidSrsFilePath = GetTestFilePath("INVALID_SRS.gpkg");
            var mockFile = SetupMockBrowserFile(invalidSrsFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile);

            // Assert
            Assert.Equal("The GeoPackage must use the LAEA Europe Spatial Reference System (SRID 3035).", result);
        }

        [Fact]
        public async Task EnsureGeoPackageWithMultipleLayersPassesWhenSingleLayerCheckIsDisabled()
        {
            // Arrange
            var multiLayerFilePath = GetTestFilePath("Test GeoPackage two layers different crs.gpkg");
            var mockFile = SetupMockBrowserFile(multiLayerFilePath);

            // Act
            var result = await _service.IsValidGeoPackageAsync(mockFile, checkForSingleLayer: false);

            // Assert
            Assert.Equal("The GeoPackage is valid.", result);
        }
    }

    public class GetTableGeometryColumnsAsyncTests : GeoPackageFileServiceTests
    {
        [Fact]
        public async Task EnsureCorrectColumnsAreReturned()
        {
            // Arrange
            var testFilePath = GetTestFilePath("eea38_validation_areas_SELECTION_CLC_v1 - VALID DATASET.gpkg");
            var connection = new SQLiteConnection($"Data Source={testFilePath};");
            await connection.OpenAsync();
            var expectedTableName = "eea38_validation_areas_selection_clc_v1__valid_dataset__eea38_validation_areas_selection_clc_v1";
            var expectedGeometryColumnName = "geom";

            // Act
            var result = await _concreteService.GetTableGeometryColumnsAsync(connection);

            // Assert
            Assert.NotEmpty(result);
            Assert.Contains(expectedTableName, result.Keys);
            Assert.Equal(expectedGeometryColumnName, result[expectedTableName]);

            // Cleanup
            await connection.CloseAsync();
        }
    }

    public class AreAllGeometriesValidInTableAsyncTests : GeoPackageFileServiceTests
    {
        [Fact]
        public async Task EnsureTrueForValidGeometries()
        {
            // Arrange
            var testFilePath = GetTestFilePath("eea38_validation_areas_SELECTION_CLC_v1 - VALID DATASET.gpkg");
            using var connection = new SQLiteConnection($"Data Source={testFilePath};");
            await connection.OpenAsync();
            var tableName = "eea38_validation_areas_selection_clc_v1__valid_dataset__eea38_validation_areas_selection_clc_v1";
            var geometryColumn = "geometry";
            var reader = new GeoPackageGeoReader();

            // Act
            var result = await _concreteService.AreAllGeometriesValidInTableAsync(connection, tableName, geometryColumn, reader);

            // Assert
            Assert.True(result);

            // Cleanup
            await connection.CloseAsync();
        }

        [Fact]
        public async Task EnsureFalseForInvalidGeometries()
        {
            // Arrange
            var testFilePath = GetTestFilePath("INVALID_GEOMETRY.gpkg");
            using var connection = new SQLiteConnection($"Data Source={testFilePath};");
            await connection.OpenAsync();
            var tableName = "eea38_validation_areas_SELECTION_CLC_v1 - VALID DATASET_INVALID_GEOMETRY";
            var geometryColumn = "geom";
            var reader = new GeoPackageGeoReader();

            // Act
            var result = await _concreteService.AreAllGeometriesValidInTableAsync(connection, tableName, geometryColumn, reader);

            // Assert
            Assert.False(result);

            // Cleanup
            await connection.CloseAsync();
        }
    }

    public class IsGeometryValidAsyncTests : GeoPackageFileServiceTests
    {
        [Fact]
        public async Task EnsureTrueForValidGeometry()
        {
            // Arrange
            var testFilePath = GetTestFilePath("eea38_validation_areas_SELECTION_CLC_v1 - VALID DATASET.gpkg");
            using var connection = new SQLiteConnection($"Data Source={testFilePath};");
            await connection.OpenAsync();
            var tableName = "eea38_validation_areas_selection_clc_v1__valid_dataset__eea38_validation_areas_selection_clc_v1";
            var geometryColumn = "geom";
            var reader = new GeoPackageGeoReader();

            using (var cmd = new SQLiteCommand($"SELECT \"{geometryColumn}\" FROM \"{tableName}\" LIMIT 1;", connection))
            using (var dataReader = await cmd.ExecuteReaderAsync())
            {
                await dataReader.ReadAsync();

                // Act
                var result = await _concreteService.IsGeometryValidAsync(dataReader, geometryColumn, reader);

                // Assert
                Assert.True(result);
            }

            // Cleanup
            await connection.CloseAsync();
        }

        [Fact]
        public async Task EnsureFalseForInvalidGeometry()
        {
            // Arrange
            var testFilePath = GetTestFilePath("INVALID_GEOMETRY.gpkg");
            using var connection = new SQLiteConnection($"Data Source={testFilePath};");
            await connection.OpenAsync();
            var tableName = "eea38_validation_areas_SELECTION_CLC_v1 - VALID DATASET_INVALID_GEOMETRY";
            var geometryColumn = "geom";
            var reader = new GeoPackageGeoReader();

            using (var cmd = new SQLiteCommand($"SELECT \"{geometryColumn}\" FROM \"{tableName}\" LIMIT 1;", connection))
            using (var dataReader = await cmd.ExecuteReaderAsync())
            {
                await dataReader.ReadAsync();

                // Act
                var result = await _concreteService.IsGeometryValidAsync(dataReader, geometryColumn, reader);

                // Assert
                Assert.False(result);
            }

            // Cleanup
            await connection.CloseAsync();
        }
    }
}
