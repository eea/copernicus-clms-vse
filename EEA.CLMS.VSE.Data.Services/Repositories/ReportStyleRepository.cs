using EEA.CLMS.VSE.Data.Core;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EEA.CLMS.VSE.Data.Services.Repositories;

public class ReportStyleRepository : IReportStyleRepository
{
    private readonly ApplicationDbContext _applicationDbContext;

    public ReportStyleRepository(ApplicationDbContext applicationDbContext)
    {
        _applicationDbContext = applicationDbContext;
    }

    public async Task<ReportStyle> Create(ReportStyle reportStyle)
    {
        var createdReportStyle = _applicationDbContext.ReportStyles.Add(reportStyle);

        await _applicationDbContext.SaveChangesAsync();

        return createdReportStyle.Entity;
    }

    public async Task<bool> DeleteById(int id)
    {
        var reportStyleToDelete = await _applicationDbContext
            .ReportStyles
            .FirstOrDefaultAsync(rs => rs.ReportStyleId == id);

        if (reportStyleToDelete == null)
        {
            return false;
        }

        _applicationDbContext.ReportStyles.Remove(reportStyleToDelete);

        await _applicationDbContext.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Gets the single report style row from the database.
    /// Throws an exception if more than one row exists.
    /// Returns null if no row is present.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when more than one report style exists.</exception>
    public async Task<ReportStyle?> GetLatestReportStyle()
    {
        var all = await _applicationDbContext.ReportStyles.ToListAsync();

        if (all.Count > 1)
            throw new InvalidOperationException("More than one report style exists in the database. Only one is allowed.");

        // As only one row can exist just return the first (and only) one
        return all.FirstOrDefault();
    }

    public Task<bool> NameExists(string name)
    {
        var lowerCaseName = name.ToLower();
        return _applicationDbContext.ReportStyles
            .AnyAsync(rs => rs.Name.ToLower() == lowerCaseName);
    }

    /// <summary>
    /// Replaces the current report style by deleting the latest one (if present)
    /// and creating a new one in a single transaction.
    /// </summary>
    public async Task<ReportStyle> ReplaceReportStyle(ReportStyle newReportStyle)
    {
        await using var transaction = await _applicationDbContext.Database.BeginTransactionAsync();

        try
        {
            var existing = await GetLatestReportStyle();
            if (existing is not null)
            {
                _applicationDbContext.ReportStyles.Remove(existing);
            }

            var created = _applicationDbContext.ReportStyles.Add(newReportStyle);
            await _applicationDbContext.SaveChangesAsync();

            await transaction.CommitAsync();
            return created.Entity;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
