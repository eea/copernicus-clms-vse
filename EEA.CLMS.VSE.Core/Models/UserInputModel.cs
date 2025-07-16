using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.Models;

/// <summary>
/// Defines the client-provided attributes required to create or edit a user
/// </summary>
[ExcludeFromCodeCoverage]
public class UserInputModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Please select a user type.")]
    public ApplicationUserType? UserType { get; set; }
}
