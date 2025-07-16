using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.CustomExceptions;

[ExcludeFromCodeCoverage]
public class FileInvalidException(string validationError) : ArgumentException(validationError)
{
    /// <summary>
    /// The specific error relating to the validation
    /// </summary>
    public string ValidationError { get; set; } = validationError;
}
