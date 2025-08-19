using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Services.Repositories;

namespace EEA.CLMS.VSE.Data.Services.Tests.Fixtures;

public class ReportStyleTestManager
{
    private readonly ReportStyleRepository _reportStyleRepository;
    private readonly VseFileRepository _vseFileRepository;
    private readonly ApplicationUserTestManager _applicationUserTestManager;
    private readonly ApplicationDbContext _dbContext;

    public ReportStyleTestManager(DatabaseFixture fixture)
    {
        _dbContext = fixture.ApplicationDbContext;
        _reportStyleRepository = new ReportStyleRepository(_dbContext);
        _vseFileRepository = new VseFileRepository(_dbContext);
        _applicationUserTestManager = new ApplicationUserTestManager(fixture);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new file.
    /// </summary>
    /// <returns>The created file.</returns>
    public async Task<VSEFile> CreateFile()
    {
        // Create a user to associate with the file
        var uploadDate = DateTimeOffset.UtcNow;
        var lockoutDate = DateTimeOffset.UtcNow;
        var uniqueIdForUser = Guid.NewGuid();
        var user = await _applicationUserTestManager.CreateUser(lockoutDate.UtcDateTime, uniqueIdForUser);

        var file = new VSEFile
        {
            DisplayName = "TestFile",
            InternalFilename = "TestFile.dotx",
            UserId = user.Id,
            UploadedAt = DateTime.UtcNow,
            FileType = FileType.ReportStyleDocument
        };

        return await _vseFileRepository.Create(file);
    }

    /// <summary>
    /// Used by a number of test methods to consistently create a new report style.
    /// </summary>
    /// <param name="fileId">The ID of the file to associate with the report style.</param>
    /// <returns>The created report style.</returns>
    public ReportStyle CreateReportStylePoco(int fileId)
    {
        var reportStyle = new ReportStyle
        {
            Name = "Test Report Style",
            VseFileId = fileId
        };

        return reportStyle;
    }
}
