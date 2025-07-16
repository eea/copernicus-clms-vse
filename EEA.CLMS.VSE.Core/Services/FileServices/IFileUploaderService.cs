using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Core.Services.FileServices;

public interface IFileUploaderService
{
    /// <summary>
    /// ensures a file is valid prior to upload
    /// </summary>
    /// <returns></returns>
    Task<bool> ValidateFile(IBrowserFile file, FileType fileType, long maxFileSizeInMb, string[] allowedFileTypes);

    /// <summary>
    /// uploads a file from the browser to storage
    /// </summary>
    /// <returns></returns>
    Task<int> UploadFileToStorage(IBrowserFile file, FileType fileType, CancellationToken cancellationToken);
}
