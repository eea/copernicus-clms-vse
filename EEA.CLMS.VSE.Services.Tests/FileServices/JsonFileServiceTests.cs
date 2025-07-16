using AutoFixture.AutoNSubstitute;
using AutoFixture;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;
using System.Text;
using EEA.CLMS.VSE.Services.FileServices;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class JsonFileServiceTests
{
    private readonly Fixture _fixture;
    private readonly IJsonFileVerificationService _service;
    private readonly IBrowserFile _file;

    protected JsonFileServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());

        _service = _fixture.Create<JsonFileVerificationService>();
        _file = Substitute.For<IBrowserFile>();
    }

    /// <summary>
    /// Sets up a mock IBrowserFile to return a stream containing the specified JSON string.
    /// Simulates reading a file uploaded via the browser.
    /// </summary>
    /// <param name="jsonContent">The JSON to read.</param>
    /// <returns>A mock IBrowserFile.</returns>
    private IBrowserFile SetupMockBrowserFile(string jsonContent)
    {
        var mockFile = Substitute.For<IBrowserFile>();

        // Mock the file name and size
        mockFile.Name.Returns("test_file.json");
        mockFile.Size.Returns(jsonContent.Length);

        // Setup the mock to return a stream that reads the JSON content
        // The file size doesn't matter here so set maxAllowedSize to any long
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(jsonContent));
        mockFile.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(stream);

        return mockFile;
    }

    public class IsValidJsonAsyncTests : JsonFileServiceTests
    {
        [Fact]
        public async Task EnsureErrorMessageReturnedWhenFileIsNull()
        {
            // Arrange
            _file.Name.Returns((string)null);

            // Act
            var result = await _service.IsValidJson(_file);

            // Assert
            Assert.Equal("File is either null or not a .json file.", result);
        }

        [Fact]
        public async Task EnsureErrorMessageReturnedWhenFileIsIncorrectType()
        {
            // Arrange
            _file.Name.Returns("this_is_not_a_json.txt");

            // Act
            var result = await _service.IsValidJson(_file);

            // Assert
            Assert.Equal("File is either null or not a .json file.", result);
        }

        [Fact]
        public async Task EnsureValidJsonReturnsExpectedString()
        {
            // Arrange
            var validJson = @"{
                                ""name"": ""John Smith"",
                                ""age"": 30,
                                ""email"": ""john.smith@abj.com"",
                                ""hobbies"": [""coding"", ""tennis"", ""stamp collecting""],
                                ""isGreat"": true
                             }";
            var mockFile = SetupMockBrowserFile(validJson);

            // Act
            var result = await _service.IsValidJson(mockFile);

            // Assert
            Assert.Equal("The JSON file is valid.", result);
        }

        [Fact]
        public async Task EnsureInvalidJsonSyntaxReturnsErrorMessage()
        {
            // Arrange
            var invalidJson = @"{
                                ""name"": ""John Smith"" // Missing comma
                                ""age"": 30,
                                ""email"": ""john.smith@abj.com"",
                                ""hobbies"": [""coding"", ""tennis"", ""stamp collecting""],
                                ""isGreat"": true
                             }";
            var mockFile = SetupMockBrowserFile(invalidJson);

            // Act
            var result = await _service.IsValidJson(mockFile);

            // Assert
            Assert.Equal("The file contains invalid JSON syntax.", result);
        }

        [Fact]
        public async Task EnsureEmptyJsonFileReturnsErrorMessage()
        {
            // Arrange
            var emptyJson = "";
            var mockFile = SetupMockBrowserFile(emptyJson);

            // Act
            var result = await _service.IsValidJson(mockFile);

            // Assert
            Assert.Equal("The file contains invalid JSON syntax.", result);
        }
    }
}