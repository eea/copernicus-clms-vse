using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

[ExcludeFromCodeCoverage]
public class ApplicationUser
{
    public string Id { get; set; }
    public string Username { get; set; }
    public string? Name { get; set; }
    public ApplicationUserType ApplicationUserType { get; set; }
    public DateTime? LastLogin { get; set; }

    /// <summary>
    /// Assumes the service providing the users will provide the correct DisplayLastLogin based on the LastLogin
    /// </summary>
    public string? DisplayLastLogin { get; set; }

    /// <summary>
    /// Defines the actions that can be applied to the user
    /// </summary>
    public List<ActionType> Actions { get; set; } = new();
}
