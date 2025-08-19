using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;
using EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

namespace EEA.CLMS.VSE.Data.Services.Tests.Repositories;

[Collection(nameof(DatabaseTestCollection))]
public class ReportStyleRepositoryTests
{
    private readonly ApplicationDbContext _applicationDbContext;
    private readonly ReportStyleRepository _reportStyleRepository;
    private readonly DatabaseFixture _fixture;
    private readonly ReportStyleTestManager _reportStyleTestManager;
    private readonly VSEFile _testFile;

    private ReportStyleRepositoryTests(DatabaseFixture fixture)
    {
        _applicationDbContext = fixture.ApplicationDbContext;
        _reportStyleRepository = new ReportStyleRepository(_applicationDbContext);
        _reportStyleTestManager = new ReportStyleTestManager(fixture);
        _testFile = _reportStyleTestManager.CreateFile().Result;
    }

    public class CreateReportStyleTests(DatabaseFixture fixture) : ReportStyleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a reportStyle is successfully created in the repository")]
        public async Task Success()
        {
            // arrange
            var reportStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);

            // act
            var createdReportStyle = await _reportStyleRepository.Create(reportStyle);

            // assert
            Assert.NotNull(createdReportStyle);
            Assert.Equal(reportStyle.Name, createdReportStyle.Name);
            Assert.Equal(reportStyle.VseFileId, createdReportStyle.VseFileId);
        }
    }

    public class DeleteReportStyleByIdTests(DatabaseFixture fixture) : ReportStyleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that a reportStyle is successfully deleted by ID")]
        public async Task EnsuresRecordDeleted()
        {
            // Arrange
            _applicationDbContext.ReportStyles.RemoveRange(_applicationDbContext.ReportStyles);
            await _applicationDbContext.SaveChangesAsync();

            var reportStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            var createdReportStyle = await _reportStyleRepository.Create(reportStyle);

            // Act
            bool deleted = await _reportStyleRepository.DeleteById(createdReportStyle.ReportStyleId);
            var latest = await _reportStyleRepository.GetLatestReportStyle();

            // Assert
            Assert.True(deleted);
            Assert.Null(latest);
        }

        [Fact]
        [Description("Ensures that no deletion occurs for a non-existing reportStyle ID")]
        public async Task EnsureNoDeletionOnMissingReportStyle()
        {
            // Act
            bool deleted = await _reportStyleRepository.DeleteById(-1);

            // Assert
            Assert.False(deleted);
        }
    }

    public class NameExistsTests(DatabaseFixture fixture) : ReportStyleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Ensures that NameExists returns true when a reportStyle with the given name exists")]
        public async Task EnsureTrueWhenNameExists()
        {
            // Arrange
            var existingReportStyleName = "Test Report Style";
            var reportStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            await _reportStyleRepository.Create(reportStyle);

            // Act
            var result = await _reportStyleRepository.NameExists(existingReportStyleName);

            // Assert
            Assert.True(result);
        }

        [Fact]
        [Description("Ensures that NameExists returns false when a reportStyle with the given name does not exist")]
        public async Task EnsureFalseWhenNameDoesNotExist()
        {
            // Arrange
            var nonExistingReportStyleName = "NonExistingReportStyle";

            // Add a reportStyle just to make it more realistic
            var reportStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            await _reportStyleRepository.Create(reportStyle);

            // Act
            var result = await _reportStyleRepository.NameExists(nonExistingReportStyleName);

            // Assert
            Assert.False(result);
        }
    }
    public class GetLatestReportStyleTests(DatabaseFixture fixture) : ReportStyleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Returns a single report style when one exists")]
        public async Task ReturnsSingleRowCorrectly()
        {
            // Arrange
            var reportStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            var created = await _reportStyleRepository.Create(reportStyle);

            // Act
            var result = await _reportStyleRepository.GetLatestReportStyle();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(created.ReportStyleId, result.ReportStyleId);
        }

        [Fact]
        [Description("Ensures that GetLatestReportStyle returns null when no report styles exist")]
        public async Task ReturnsNullWhenNoneExist()
        {
            // Clear the ReportStyle table
            _applicationDbContext.ReportStyles.RemoveRange(_applicationDbContext.ReportStyles);
            await _applicationDbContext.SaveChangesAsync();

            // Act
            var latest = await _reportStyleRepository.GetLatestReportStyle();

            // Assert
            Assert.Null(latest);
        }

        [Fact]
        [Description("Throws exception when more than one report style exists")]
        public async Task ThrowsWhenMoreThanOneExists()
        {
            // Arrange
            var rs1 = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            var rs2 = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);

            await _reportStyleRepository.Create(rs1);
            await _reportStyleRepository.Create(rs2);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _reportStyleRepository.GetLatestReportStyle());

            Assert.Equal("More than one report style exists in the database. Only one is allowed.", exception.Message);
        }
    }
    public class ReplaceReportStyleTests(DatabaseFixture fixture) : ReportStyleRepositoryTests(fixture)
    {
        [Fact]
        [Description("Replaces an existing report style with a new one")]
        public async Task ReplacesExistingReportStyle()
        {
            // Arrange
            // Ensure DB is empty
            _applicationDbContext.ReportStyles.RemoveRange(_applicationDbContext.ReportStyles);
            await _applicationDbContext.SaveChangesAsync();

            var oldStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            await _reportStyleRepository.Create(oldStyle);
            await _applicationDbContext.SaveChangesAsync();

            var newStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            newStyle.Name = "Replacement Style";

            // Act
            var result = await _reportStyleRepository.ReplaceReportStyle(newStyle);

            // Assert
            var current = await _reportStyleRepository.GetLatestReportStyle();
            Assert.NotNull(current);
            Assert.Equal("Replacement Style", current.Name);
            Assert.Equal(result.ReportStyleId, current.ReportStyleId);
        }

        [Fact]
        [Description("Creates a new report style when none exists")]
        public async Task CreatesWhenNoneExist()
        {
            // Arrange
            // Ensure DB is empty
            _applicationDbContext.ReportStyles.RemoveRange(_applicationDbContext.ReportStyles);
            await _applicationDbContext.SaveChangesAsync();

            var newStyle = _reportStyleTestManager.CreateReportStylePoco(_testFile.VseFileId);
            newStyle.Name = "New Report Style";

            // Act
            var result = await _reportStyleRepository.ReplaceReportStyle(newStyle);

            // Assert
            var current = await _reportStyleRepository.GetLatestReportStyle();
            Assert.NotNull(current);
            Assert.Equal("New Report Style", current.Name);
        }

        [Fact]
        [Description("Rolls back transaction if an error occurs during report style replacement")]
        public async Task RollsBackTransactionOnFailure()
        {
            // Arrange
            // Ensure DB is empty
            _applicationDbContext.ReportStyles.RemoveRange(_applicationDbContext.ReportStyles);
            await _applicationDbContext.SaveChangesAsync();

            // Add initial valid ReportStyle
            var originalStyle = _reportStyleTestManager.CreateReportStylePoco(1);
            originalStyle.Name = "Original Style";
            await _reportStyleRepository.Create(originalStyle);

            // Insert invalid ReportStyle (null name violates NOT NULL constraint)
            var invalidStyle = new ReportStyle
            {
                Name = null!,
                VseFileId = 2
            };

            // Act
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                _reportStyleRepository.ReplaceReportStyle(invalidStyle));

            // Assert
            // Check original style is still there
            var remaining = await _reportStyleRepository.GetLatestReportStyle();
            Assert.NotNull(remaining);
            Assert.Equal("Original Style", remaining.Name);
        }
    }
}
