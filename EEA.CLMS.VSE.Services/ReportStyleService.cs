using EEA.CLMS.VSE.Core;
using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Core.Services;
using EEA.CLMS.VSE.Data.Core.Entities;
using EEA.CLMS.VSE.Data.Core.Repositories;

namespace EEA.CLMS.VSE.Services;

public class ReportStyleService : IReportStyleService
{
    private readonly IReportStyleRepository _reportStyleRepository;

    public ReportStyleService(IReportStyleRepository reportStyleRepository)
    {
        _reportStyleRepository = reportStyleRepository;
    }

    public async Task<ReportStyleDisplay?> GetLatestDisplayReportStyle()
    {
        var latest = await _reportStyleRepository.GetLatestReportStyle();
        if (latest is null) return null;

        return new ReportStyleDisplay
        {
            Id = latest.ReportStyleId,
            VseFileId = latest.VseFileId,
            DisplayName = latest.Name,
            // The report style should always be deleteable
            Actions = new List<ActionType> { ActionType.Download, ActionType.Delete }
        };
    }

    public async Task<int> CreateNewReportStyle(ReportStyleInputModel reportStyleInputModel)
    {
        if (await _reportStyleRepository.NameExists(reportStyleInputModel.Name))
        {
            throw new Exception($"A report style with the name '{reportStyleInputModel.Name}' already exists, report style upload failed.");
        }

        var reportStyle = new ReportStyle
        {
            Name = reportStyleInputModel.Name,
            VseFileId = reportStyleInputModel.VseFileId
        };

        var createdReportStyle = await _reportStyleRepository.ReplaceReportStyle(reportStyle);

        return createdReportStyle.ReportStyleId;
    }

    public async Task<int> DeleteReportStyle(int ReportStyleId)
    {
        bool success = await _reportStyleRepository.DeleteById(ReportStyleId);
        if (!success)
        {
            throw new HttpRequestException($"Failed to find report style with ID {ReportStyleId}");
        }
        return ReportStyleId;
    }
}
