using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace EEA.CLMS.VSE.Core.Validation;

public class PasswordPolicyAttribute : ValidationAttribute
{
    public const int DefaultRequiredLength = 12;
    public const bool DefaultRequireDigit = true;
    public const bool DefaultRequireLowercase = true;
    public const bool DefaultRequireUppercase = true;
    public const bool DefaultRequireNonAlphanumeric = true;
    public const int DefaultRequiredUniqueChars = 1;

    public int RequiredLength { get; set; } = DefaultRequiredLength;
    public bool RequireDigit { get; set; } = DefaultRequireDigit;
    public bool RequireLowercase { get; set; } = DefaultRequireLowercase;
    public bool RequireUppercase { get; set; } = DefaultRequireUppercase;
    public bool RequireNonAlphanumeric { get; set; } = DefaultRequireNonAlphanumeric;
    public int RequiredUniqueChars { get; set; } = DefaultRequiredUniqueChars;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string password || string.IsNullOrEmpty(password))
        {
            return ValidationResult.Success; // [Required] should handle null/empty
        }

        if (password.Length < RequiredLength)
        {
            return new ValidationResult($"Password must be at least {RequiredLength} characters long.");
        }

        if (RequireDigit && !password.Any(char.IsDigit))
        {
            return new ValidationResult("Password must have at least one digit ('0'-'9').");
        }

        if (RequireLowercase && !password.Any(char.IsLower))
        {
            return new ValidationResult("Password must have at least one lowercase ('a'-'z').");
        }

        if (RequireUppercase && !password.Any(char.IsUpper))
        {
            return new ValidationResult("Password must have at least one uppercase ('A'-'Z').");
        }

        if (RequireNonAlphanumeric && password.All(char.IsLetterOrDigit))
        {
            return new ValidationResult("Password must have at least one non-alphanumeric character.");
        }

        if (RequiredUniqueChars > 1 && password.Distinct().Count() < RequiredUniqueChars)
        {
            return new ValidationResult($"Password must have at least {RequiredUniqueChars} unique characters.");
        }

        return ValidationResult.Success;
    }
}
