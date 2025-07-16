using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Core.Services.FileServices;

public interface IFileVerificationService
{
    /// <summary>
    /// Determines whether or not a file is valid, based on specific business logic of the implementer
    /// </summary>
    /// <returns></returns>
    Task<bool> IsFileValid(IBrowserFile file, long maxFileSizeInMegabytes, string[] allowedFileTypes);
}
