using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Data.Core.Repositories;

public interface IReportStyleRepository
{
    /// <summary>
    /// Creates and returns a Report Style
    /// </summary>
    /// <returns></returns>
    Task<ReportStyle> Create(ReportStyle file);

    /// <summary>
    /// Deletes a given Report Style by ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> DeleteById(int id);

    /// <summary>
    /// Get the most recent report style
    /// <returns>Most recent ReportStyle or null if none exist</returns>
    /// </summary>
    Task<ReportStyle?> GetLatestReportStyle();

    /// <summary>
    /// Determines whether the given report style name already exists
    /// </summary>
    /// <param name="name"></param>
    /// <returns><c>true</c> if the report style already exists else <c>false</c>.</returns>
    Task<bool> NameExists(string name);

    /// <summary>
    /// Replaces the existing report style (if present)
    /// </summary>
    /// <param name="newReportStyle"></param>
    /// <returns></returns>
    Task<ReportStyle> ReplaceReportStyle(ReportStyle newReportStyle);
}
