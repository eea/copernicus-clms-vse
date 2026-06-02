using System.ComponentModel.DataAnnotations;
using EEA.CLMS.VSE.Core.Validation;
using Xunit;

namespace EEA.CLMS.VSE.Core.Tests.Validation;

public class PasswordPolicyAttributeTests
{
    private readonly PasswordPolicyAttribute _attribute = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IsValid_ReturnsSuccess_ForNullOrEmpty(string? value)
    {
        var result = _attribute.GetValidationResult(value, new ValidationContext(new object()));
        Assert.Equal(ValidationResult.Success, result);
    }

    [Fact]
    public void IsValid_ReturnsSuccess_ForValidPassword()
    {
        var result = _attribute.GetValidationResult("Password123!", new ValidationContext(new object()));
        Assert.Equal(ValidationResult.Success, result);
    }

    [Fact]
    public void IsValid_ReturnsError_WhenTooShort()
    {
        var result = _attribute.GetValidationResult("Pass1!", new ValidationContext(new object()));
        Assert.NotNull(result);
        Assert.Equal("Password must be at least 12 characters long.", result.ErrorMessage);
    }

    [Fact]
    public void IsValid_ReturnsError_WhenMissingDigit()
    {
        var result = _attribute.GetValidationResult("Password!!!!", new ValidationContext(new object()));
        Assert.NotNull(result);
        Assert.Equal("Password must have at least one digit ('0'-'9').", result.ErrorMessage);
    }

    [Fact]
    public void IsValid_ReturnsError_WhenMissingLowercase()
    {
        var result = _attribute.GetValidationResult("PASSWORD123!", new ValidationContext(new object()));
        Assert.NotNull(result);
        Assert.Equal("Password must have at least one lowercase ('a'-'z').", result.ErrorMessage);
    }

    [Fact]
    public void IsValid_ReturnsError_WhenMissingUppercase()
    {
        var result = _attribute.GetValidationResult("password123!", new ValidationContext(new object()));
        Assert.NotNull(result);
        Assert.Equal("Password must have at least one uppercase ('A'-'Z').", result.ErrorMessage);
    }

    [Fact]
    public void IsValid_ReturnsError_WhenMissingNonAlphanumeric()
    {
        var result = _attribute.GetValidationResult("Password1234", new ValidationContext(new object()));
        Assert.NotNull(result);
        Assert.Equal("Password must have at least one non-alphanumeric character.", result.ErrorMessage);
    }

    [Fact]
    public void IsValid_ReturnsSuccess_WithCustomLength()
    {
        var attribute = new PasswordPolicyAttribute { RequiredLength = 6 };
        var result = attribute.GetValidationResult("Pass1!", new ValidationContext(new object()));
        Assert.Equal(ValidationResult.Success, result);
    }

    [Fact]
    public void IsValid_ReturnsError_WithCustomUniqueChars()
    {
        var attribute = new PasswordPolicyAttribute { RequiredUniqueChars = 10 };
        // "Password123!" has: P, a, s, s, w, o, r, d, 1, 2, 3, ! -> P, a, s, w, o, r, d, 1, 2, 3, ! (11 unique)
        // "Pass1!" has: P, a, s, s, 1, ! -> P, a, s, 1, ! (5 unique)
        var result = attribute.GetValidationResult("aaaaa11111!", new ValidationContext(new object())); // a, 1, ! (3 unique)
        Assert.NotNull(result);
        Assert.Equal("Password must be at least 12 characters long.", result.ErrorMessage);
    }

    [Fact]
    public void IsValid_ReturnsSuccess_WithDisabledRequirements()
    {
        var attribute = new PasswordPolicyAttribute
        {
            RequireDigit = false,
            RequireLowercase = false,
            RequireUppercase = false,
            RequireNonAlphanumeric = false,
            RequiredLength = 1
        };
        var result = attribute.GetValidationResult("A", new ValidationContext(new object()));
        Assert.Equal(ValidationResult.Success, result);
    }
}
