using System.Data.Common;
using System.Threading.Tasks;
using EEA.CLMS.VSE.Core.Services.FileServices;
using Microsoft.AspNetCore.Components.Forms;

namespace EEA.CLMS.VSE.Services.FileServices;

public interface IJsonFileVerificationService : IFileVerificationService
{
    /// <summary>
    /// Checks if the JSON is valid.
    /// </summary>
    /// <param name="file">The JSON file to validate.</param>
    /// <returns>A string detailing the validation result of the JSON.</returns>
    Task<string> IsValidJson(IBrowserFile file);
}