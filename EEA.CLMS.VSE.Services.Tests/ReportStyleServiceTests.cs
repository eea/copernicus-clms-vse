using System.ComponentModel;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using NSubstitute;

namespace EEA.CLMS.VSE.Services.Tests;

public class ReportStyleServiceTests
{
    private readonly IFixture _fixture;
    private readonly IReportStyleRepository _reportStyleRepository;
    private readonly ReportStyleService _reportStyleService;

    public ReportStyleServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
        _reportStyleRepository = _fixture.Freeze<IReportStyleRepository>();
        _reportStyleService = _fixture.Create<ReportStyleService>();
    }

    public class CreateNewReportStyle : ReportStyleServiceTests
    {
        [Fact]
        [Description("Ensures that a new reportStyle is created and its ID is returned")]
        public async Task ReturnsNewReportStyleId()
        {
            // Arrange
            var reportStyleInputModel = new ReportStyleInputModel
            {
                Name = "New ReportStyle",
                VseFileId = 1
            };

            var createdReportStyle = new ReportStyle
            {
                ReportStyleId = 1,
                Name = "New ReportStyle",
                VseFileId = 1
            };

            _reportStyleRepository.NameExists("New ReportStyle").Returns(false);
            _reportStyleRepository.ReplaceReportStyle(Arg.Any<ReportStyle>()).Returns(createdReportStyle);


            // Act
            int result = await _reportStyleService.CreateNewReportStyle(reportStyleInputModel);

            // Assert
            Assert.Equal(1, result);
        }

        [Fact]
        [Description("Ensures that an exception is thrown if the reportStyle name already exists")]
        public async Task EnsureExceptionIsThrownIfNameExists()
        {
            // Arrange
            var reportStyleInputModel = new ReportStyleInputModel
            {
                Name = "Existing ReportStyle",
                VseFileId = 1
            };

            _reportStyleRepository.NameExists(Arg.Any<string>()).Returns(Task.FromResult(true));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<Exception>(async () =>
                await _reportStyleService.CreateNewReportStyle(reportStyleInputModel));

            Assert.Equal("A report style with the name 'Existing ReportStyle' already exists, report style upload failed.", exception.Message);
        }
    }

    public class DeleteReportStyle : ReportStyleServiceTests
    {
        [Fact]
        [Description("Ensures that a reportStyle is deleted and its ID is returned")]
        public async Task DeletesReportStyleAndReturnsId()
        {
            // Arrange
            int reportStyleId = 1;

            _reportStyleRepository.DeleteById(reportStyleId).Returns(true);

            // Act
            int result = await _reportStyleService.DeleteReportStyle(reportStyleId);

            // Assert
            Assert.Equal(reportStyleId, result);
        }

        [Fact]
        [Description("Ensures that an exception is thrown when the reportStyle dataset is not found")]
        public async Task ThrowsExceptionWhenNotFound()
        {
            // Arrange
            int reportStyleId = 1;

            _reportStyleRepository.DeleteById(reportStyleId).Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<HttpRequestException>(() => _reportStyleService.DeleteReportStyle(reportStyleId));
            Assert.Equal($"Failed to find report style with ID {reportStyleId}", exception.Message);
        }
    }

    public class GetLatestDisplayReportStyleTests : ReportStyleServiceTests
    {
        [Fact]
        [Description("Ensures that a DisplayReportStyle is returned when a latest ReportStyle exists")]
        public async Task ReturnsDisplayStyleWhenLatestExists()
        {
            // Arrange
            var reportStyle = new ReportStyle
            {
                ReportStyleId = 123,
                Name = "Latest Style",
                VseFileId = 1001
            };

            _reportStyleRepository.GetLatestReportStyle().Returns(reportStyle);

            // Act
            var result = await _reportStyleService.GetLatestDisplayReportStyle();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(123, result!.Id);
            Assert.Equal("Latest Style", result.DisplayName);
            Assert.Equal(1001, result.VseFileId);
            Assert.Contains(ActionType.Download, result.Actions);
            Assert.Contains(ActionType.Delete, result.Actions);
        }

        [Fact]
        [Description("Ensures null is returned when no ReportStyles exist")]
        public async Task ReturnsNullWhenNoLatestExists()
        {
            // Arrange
            _reportStyleRepository.GetLatestReportStyle().Returns((ReportStyle?)null);

            // Act
            var result = await _reportStyleService.GetLatestDisplayReportStyle();

            // Assert
            Assert.Null(result);
        }
    }
}
