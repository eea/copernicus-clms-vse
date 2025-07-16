using Microsoft.AspNetCore.Components.Forms;
using NetTopologySuite.IO;
using System.Data.SQLite;
using System.Data.Common;
using System.Text.Json;

namespace EEA.CLMS.VSE.Services.FileServices;

/// <summary>
/// Services related to handling JSONs.
/// The methods take in IBrowserFile objects for convenience given they will only be used in the context of browser file uploads.
/// </summary>
public class JsonFileVerificationService : GenericFileVerificationService, IJsonFileVerificationService
{
    /// <summary>
    /// Checks if a JSON file is valid and performs various validation checks.
    /// </summary>
    /// <param name="file">The JSON file to validate.</param>
    /// <returns>The first validation error that is found or a specified string if the JSON is valid.</returns>
    public async Task<string> IsValidJson(IBrowserFile file)
    {
        if (file == null || string.IsNullOrEmpty(file.Name) || !IsValidFileType(file, new[] { "json" }))
        {
            return "File is either null or not a .json file.";
        }

        try
        {
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            var jsonContent = await reader.ReadToEndAsync();

            // Check if the content is valid JSON
            try
            {
                JsonDocument.Parse(jsonContent);
            }
            catch (JsonException)
            {
                return "The file contains invalid JSON syntax.";
            }

            return "The JSON file is valid.";
        }
        catch (Exception ex)
        {
            return $"An error occurred while validating the JSON file: {ex.Message}";
        }
    }
}