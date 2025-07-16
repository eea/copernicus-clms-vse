using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

/// <summary>
/// Services related to handling QC tool output.
/// The methods take in IBrowserFile objects for convenience given they will only be used in the context of browser file
/// uploads.
/// </summary>
public class QcToolOutputFileVerificationService : GenericFileVerificationService, IFileVerificationService
{
    private readonly IJsonFileVerificationService _jsonFileVerificationService;

    public QcToolOutputFileVerificationService(IJsonFileVerificationService jsonFileVerificationService)
    {
        _jsonFileVerificationService = jsonFileVerificationService;
    }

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

        // finally, validate the JSON
        return IsValidJson(file);
    }


    /// <summary>
    /// Checks if the JSON is valid.
    /// </summary>
    /// <param name="file">The JSON file to validate.</param>
    private async Task<bool> IsValidJson(IBrowserFile file)
    {
        var validationResult = await _jsonFileVerificationService.IsValidJson(file);
        if (!string.IsNullOrEmpty(validationResult) && validationResult != "The JSON file is valid.")
        {
            throw new FileInvalidException($"JSON validation failed: {validationResult}");
        }

        return true;
    }
}
