namespace EEA.CLMS.VSE.Core.Services.FileServices;

public interface IFileDownloaderService
{
    /// <summary>
    /// Downloads a file from storage
    /// </summary>
    /// <param name="vseFileId"></param>
    /// <returns></returns>
    Task<Stream> GetFileByFileId(int vseFileId);
}
