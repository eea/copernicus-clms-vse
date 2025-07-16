using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

public class ReportFileVerificationService : GenericFileVerificationService, IFileVerificationService
{
    /// <summary>
    /// Validates a report file, ensuring it is a valid PDF or Word file.
    /// </summary>
    /// <param name="file">The report file to validate.</param>
    /// <param name="maxFileSizeInMb">The maximum allowed file size in megabytes.</param>
    /// <param name="allowedFileTypes">The allowed file types.</param>
    /// <returns>True if file is valid.</returns>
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

        // finally, validate the report
        return IsValidDocument(file);
    }

    private async Task<bool> IsValidDocument(IBrowserFile file)
    {
        if (IsWordDocument(file))
        {
            return true;
        }
        else if (IsPdfDocument(file))
        {
            return true;
        }
        else
        {
            throw new FileInvalidException(
                $"Unsupported file type. Expected: PDF or Word document."
            );
        }
    }

    private bool IsWordDocument(IBrowserFile file)
    {
        string[] wordMimeTypes = new[]
        {
            "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        };

        return wordMimeTypes.Contains(file.ContentType);
    }

    private bool IsPdfDocument(IBrowserFile file)
    {
        return file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);
    }
}

