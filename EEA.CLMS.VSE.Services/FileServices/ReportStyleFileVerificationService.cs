using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

public class ReportStyleFileVerificationService : GenericFileVerificationService, IFileVerificationService
{
    public Task<bool> IsFileValid(IBrowserFile file, long maxFileSizeInMb, string[] allowedFileTypes)
    {
        // ensure it's the correct file type
        if (!IsValidFileType(file, allowedFileTypes))
        {
            string allowedTypesMessage = string.Join(", ", allowedFileTypes);
            throw new FileInvalidException($"File is not in an allowed format. Allowed formats are: {allowedTypesMessage}");
        }

        // ensure it doesn't exceed the expected file size
        if (!IsValidFileSize(file, maxFileSizeInMb))
        {
            throw new FileInvalidException($"File size cannot exceed {maxFileSizeInMb}MB");
        }

        return Task.FromResult(true);
    }
}
