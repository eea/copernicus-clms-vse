using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests.FileServices;

public class ReportFileVerificationServiceTests
{
    private readonly Fixture _fixture;

    public ReportFileVerificationServiceTests()
    {
        _fixture = new Fixture();
        _fixture.Customize(new AutoNSubstituteCustomization());
    }

    public class IsFileValid : ReportFileVerificationServiceTests
    {
        [Fact]
        public async Task EnsuresTrueWhenValidPdfFile()
        {
            // Arrange
            var reportFileVerificationService = new ReportFileVerificationService();

            var file = _fixture.Freeze<IBrowserFile>();
            file.ContentType.Returns("application/pdf");
            file.Size.Returns(1000);
            file.Name.Returns("test.pdf");

            // Act
            bool result = await reportFileVerificationService.IsFileValid(file, 10000, new[] { "pdf" });

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task EnsuresTrueWhenValidWordFile()
        {
            // Arrange
            var reportFileVerificationService = new ReportFileVerificationService();

            var file = _fixture.Freeze<IBrowserFile>();
            file.ContentType.Returns("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            file.Size.Returns(1000);
            file.Name.Returns("test.docx");

            // Act
            bool result = await reportFileVerificationService.IsFileValid(file, 10000, new[] { "docx" });

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task FailsWhenInvalidFileType()
        {
            // Arrange
            var reportFileVerificationService = new ReportFileVerificationService();

            var file = _fixture.Freeze<IBrowserFile>();
            file.ContentType.Returns("application/zip");
            file.Size.Returns(1000);
            file.Name.Returns("test.zip");

            // Act and Assert
            await Assert.ThrowsAsync<FileInvalidException>(() => reportFileVerificationService.IsFileValid(file, 10000, new[] { "pdf", "docx" }));
        }

        [Fact]
        public async Task FailsWhenFileSizeExceedsLimit()
        {
            // Arrange
            var reportFileVerificationService = new ReportFileVerificationService();

            var file = _fixture.Freeze<IBrowserFile>();
            file.ContentType.Returns("application/pdf");

            // 11 MB in bytes
            file.Size.Returns(11 * 1024 * 1024); // Set file size above the 10MB limit
            file.Name.Returns("test.pdf");

            // Act and Assert
            var exception = await Assert.ThrowsAsync<FileInvalidException>(() =>
                reportFileVerificationService.IsFileValid(file, 10, new[] { "pdf" })); // Max size set to 10MB

            Assert.Equal("File size cannot exceed 10MB", exception.Message);
        }

        [Fact]
        public async Task FailsWhenFileHasIncorrectMimeType()
        {
            // Arrange
            var reportFileVerificationService = new ReportFileVerificationService();

            var file = _fixture.Freeze<IBrowserFile>();
            file.ContentType.Returns("text/plain");
            file.Size.Returns(1000);
            // Valid extension but not valid MIME type
            file.Name.Returns("test.docx");

            // Act and Assert
            var exception = await Assert.ThrowsAsync<FileInvalidException>(() =>
                reportFileVerificationService.IsFileValid(file, 10000, new[] { "docx" }));

            Assert.Equal("Unsupported file type. Expected: PDF or Word document.", exception.Message);
        }
    }
}