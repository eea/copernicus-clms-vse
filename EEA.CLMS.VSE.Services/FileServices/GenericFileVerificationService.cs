using EEA.CLMS.VSE.Core.CustomExceptions;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

/// <summary>
/// Contains all generic methods for how files should be validated
/// </summary>
public abstract class GenericFileVerificationService : IFileVerificationService
{
    /// <summary>
    /// Checks if the file is valid. Checks only file size and extension
    /// </summary>
    /// <param name="file">The file to validate.</param>
    /// <param name="maxFileSizeInBytes">The maximum allowed file size in Megabytes.</param>
    /// <returns>True if the file size is valid, otherwise false.</returns>
    public Task<bool> IsFileValid(IBrowserFile file, long maxFileSizeInMegabytes, string[] allowedFileTypes)
    {
        if (!IsValidFileSize(file, maxFileSizeInMegabytes))
        {
            throw new FileInvalidException($"File size cannot exceed {maxFileSizeInMegabytes}MB");
        }

        if (!IsValidFileType(file, allowedFileTypes))
        {
            throw new FileInvalidException($"Invalid file type. Allowed types are: {string.Join(", ", allowedFileTypes)}");
        }

        return Task.FromResult(true);
    }

    /// <summary>
    /// Checks if the file size is valid.
    /// </summary>
    /// <param name="file">The file to validate.</param>
    /// <param name="maxFileSizeInMegabytes">The maximum allowed file size in Megabytes.</param>
    /// <returns>True if the file size is valid, otherwise false.</returns>
    protected bool IsValidFileSize(IBrowserFile file, long maxFileSizeInMegabytes)
    {
        long maxSizeInBytes = maxFileSizeInMegabytes * 1024 * 1024; // Convert MB to bytes
        return file.Size <= maxSizeInBytes;
    }

    /// <summary>
    /// Checks if the file type is valid.
    /// </summary>
    /// <param name="file">The file to validate.</param>
    /// <param name="allowedTypes">The allowed file types.</param>
    /// <returns>True if the file type is valid, otherwise false.</returns>
    protected bool IsValidFileType(IBrowserFile file, string[] allowedTypes)
    {
        // check whether or not the file extension (from the filename) matches any of the supplied extensions
        return allowedTypes
            .Select(a => "." + a.ToLower())
            .Contains(Path.GetExtension(file.Name).ToLower());
    }
}
