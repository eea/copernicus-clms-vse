using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Data.Core;

[ExcludeFromCodeCoverage]
public class EntityNotFoundException(string recordId) : ArgumentException
{
    /// <summary>
    /// Represents the ID of the record trying to be retrieved/updated/deleted
    /// </summary>
    public string RecordId { get; set; } = recordId;
}
