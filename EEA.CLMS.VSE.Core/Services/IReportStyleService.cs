using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;

namespace EEA.CLMS.VSE.Core.Services;

/// <summary>
/// Service contract definitions for interacting with report styles
/// </summary>
public interface IReportStyleService
{
    /// <summary>
    /// Get the most recent report style for display purposes
    /// </summary>
    Task<ReportStyleDisplay?> GetLatestDisplayReportStyle();

    /// <summary>
    /// Create a new report style
    /// </summary>
    /// <returns>ID of the created report style</returns>
    Task<int> CreateNewReportStyle(ReportStyleInputModel reportStyle);

    /// <summary>
    /// Deletes a report style
    /// </summary>
    /// <returns>ID of the deleted report style</returns>
    Task<int> DeleteReportStyle(int reportStyleId);
}
