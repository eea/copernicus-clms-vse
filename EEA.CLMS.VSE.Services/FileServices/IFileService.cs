using EEA.CLMS.VSE.Core.ServiceData;
using EEA.CLMS.VSE.Data.Core.Entities;

namespace EEA.CLMS.VSE.Services.FileServices;

public interface IFileService
{
    /// <summary>
    /// Returns a formatted FileDisplay based on a DAL POCO
    /// </summary>
    /// <param name="vseFileId"></param>
    /// <returns></returns>
    Task<FileDisplay> GetFileDisplayForFileId(int vseFileId);
    /// <summary>
    /// Returns a formatted FileDisplay based on a DAL POCO
    /// </summary>
    /// <param name="file"></param>
    /// <returns></returns>
    FileDisplay GetFileDisplayForFile(VSEFile file);
}
