using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.CustomExceptions;

[ExcludeFromCodeCoverage]
public class UserIsDeactivatedException(string userId) : ArgumentException
{
    /// <summary>
    /// Represents the ID of the user trying to be retrieved/updated/deleted
    /// </summary>
    public string UserId { get; set; } = userId;
}
