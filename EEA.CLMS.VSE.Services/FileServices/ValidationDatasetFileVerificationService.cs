
using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;
public class ValidationDatasetFileVerificationService : GenericFileVerificationService, IFileVerificationService
{
    private readonly IGeoPackageFileVerificationService _geoPackageFileVerificationService;

    public ValidationDatasetFileVerificationService(IGeoPackageFileVerificationService geoPackageFileVerificationService)
    {
        _geoPackageFileVerificationService = geoPackageFileVerificationService;
    }

    public Task<bool> IsFileValid(IBrowserFile file, long maxFileSizeInMb, string[] allowedFileTypes)
    {
        if (!IsValidFileType(file, allowedFileTypes))
        {
            string allowedTypesMessage = string.Join(", ", allowedFileTypes);
            throw new FileInvalidException($"File is not in an allowed format. Allowed formats are: {allowedTypesMessage}");
        }

        if (!IsValidFileSize(file, maxFileSizeInMb))
        {
            throw new FileInvalidException($"File size cannot exceed {maxFileSizeInMb}MB");
        }

        return IsValidGeoPackageAsync(file, false);
    }

    /// <summary>
    /// Checks if the GeoPackage is valid, checking based on checkForSingleLayer
    /// </summary>
    /// <param name="file">The GeoPackage file to validate.</param>
    /// <param name="checkForSingleLayer">Specifies whether to perform the single-layer check.</param>
    private async Task<bool> IsValidGeoPackageAsync(IBrowserFile file, bool checkForSingleLayer)
    {
        var validationResult = await _geoPackageFileVerificationService.IsValidGeoPackageAsync(file, checkForSingleLayer);
        if (!string.IsNullOrEmpty(validationResult) && validationResult != "The GeoPackage is valid.")
        {
            throw new FileInvalidException($"GeoPackage validation failed: {validationResult}");
        }

        return true;
    }
}