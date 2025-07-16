using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

public class BoundaryFileVerificationService : GenericFileVerificationService, IFileVerificationService
{
    private readonly IGeoPackageFileVerificationService _geoPackageFileVerificationService;

    public BoundaryFileVerificationService(IGeoPackageFileVerificationService geoPackageFileVerificationService)
    {
        _geoPackageFileVerificationService = geoPackageFileVerificationService;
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

        // finally, validate the geopackage
        return IsValidGeoPackageAsync(file);
    }


    /// <summary>
    /// Checks if the GeoPackage is valid.
    /// </summary>
    /// <param name="file">The GeoPackage file to validate.</param>
    private async Task<bool> IsValidGeoPackageAsync(IBrowserFile file)
    {
        var validationResult = await _geoPackageFileVerificationService.IsValidGeoPackageAsync(file);
        if (!string.IsNullOrEmpty(validationResult) && validationResult != "The GeoPackage is valid.")
        {
            throw new FileInvalidException($"GeoPackage validation failed: {validationResult}");
        }

        return true;
    }
}
