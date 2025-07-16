using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using EEA.CLMS.VSE.Core.Extensions;

namespace EEA.CLMS.VSE.Core.Tests.Extensions;

public class ConditionalRequiredAttributeTests
{
    [Fact]
    [Description("Validates that ExternalSecret is not required when IsUsingInternalVseService is true.")]
    public void ReturnsSuccessWhenConditionIsNotMet()
    {
        // Arrange
        var model = new TestModel
        {
            IsUsingInternalVseService = true,
            ExternalSecret = null
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        // Validation should succeed
        Assert.True(isValid);

        // There should be no validation errors
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that an error is returned when IsUsingInternalVseService is false and ExternalSecret is null.")]
    public void ReturnsErrorWhenConditionIsMetAndValueIsNull()
    {
        // Arrange
        var model = new TestModel
        {
            IsUsingInternalVseService = false,
            ExternalSecret = null
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        // Validation should fail
        Assert.False(isValid);

        // Find the error message for ExternalSecret
        var externalSecretError = validationResults.FirstOrDefault(r => r.MemberNames.Contains(nameof(TestModel.ExternalSecret)));
        Assert.NotNull(externalSecretError);
        Assert.Equal("Please enter the external secret.", externalSecretError.ErrorMessage);
    }

    [Fact]
    [Description("Validates that an error is returned when IsUsingInternalVseService is false and ExternalSecret is whitespace.")]
    public void ReturnsErrorWhenConditionIsMetAndValueIsWhitespace()
    {
        // Arrange
        var model = new TestModel
        {
            IsUsingInternalVseService = false,
            ExternalSecret = "  "
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        // Validation should fail
        Assert.False(isValid);

        // Find the error message for ExternalSecret
        var externalSecretError = validationResults.FirstOrDefault(r => r.MemberNames.Contains(nameof(TestModel.ExternalSecret)));
        Assert.NotNull(externalSecretError);
        Assert.Equal("Please enter the external secret.", externalSecretError.ErrorMessage);
    }

    [Fact]
    [Description("Check the validation succeeds when IsUsingInternalVseService is false and a value is provided.")]
    public void ReturnsSuccessWhenConditionIsMetAndValueIsProvided()
    {
        // Arrange
        var model = new TestModel
        {
            IsUsingInternalVseService = false,
            ExternalSecret = "ExampleSecret"
        };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        // Validation should succeed
        Assert.True(isValid);

        // There should be no validation errors
        Assert.Empty(validationResults);
    }

    private class TestModel
    {
        public bool IsUsingInternalVseService { get; set; }

        [ConditionalRequired("IsUsingInternalVseService", false, ErrorMessage = "Please enter the external secret.")]
        public string ExternalSecret { get; set; }
    }
}

public class ValidYearAttributeTests
{
    [Fact]
    [Description("Validates that a year within the valid range succeeds.")]
    public void ReturnsSuccessWhenYearIsWithinRange()
    {
        // Arrange
        int currentYear = DateTime.UtcNow.Year;
        var model = new TestModel { Year = currentYear };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that a year below the minimum range fails.")]
    public void ReturnsErrorWhenYearIsBelowRange()
    {
        // Arrange
        var model = new TestModel { Year = 1999 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        var yearError = validationResults.FirstOrDefault(r => r.MemberNames.Contains(nameof(TestModel.Year)));
        Assert.NotNull(yearError);
        Assert.Equal("The year must be between 2000 and the current year.", yearError.ErrorMessage);
    }

    [Fact]
    [Description("Validates that a year above the maximum range fails.")]
    public void ReturnsErrorWhenYearIsAboveRange()
    {
        // Arrange
        int currentYear = DateTime.UtcNow.Year;
        var model = new TestModel { Year = currentYear + 1 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        var yearError = validationResults.FirstOrDefault(r => r.MemberNames.Contains(nameof(TestModel.Year)));
        Assert.NotNull(yearError);
        Assert.Equal("The year must be between 2000 and the current year.", yearError.ErrorMessage);
    }

    [Fact]
    [Description("Validates that a null year succeeds.")]
    public void ReturnsSuccessWhenYearIsNull()
    {
        // Arrange
        var model = new TestModel { Year = null };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that a year exactly on the minimum boundary succeeds.")]
    public void ReturnsSuccessWhenYearIsOnMinBoundary()
    {
        // Arrange
        var model = new TestModel { Year = 2000 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that a year exactly on the maximum boundary succeeds.")]
    public void ReturnsSuccessWhenYearIsOnMaxBoundary()
    {
        // Arrange
        int currentYear = DateTime.UtcNow.Year;
        var model = new TestModel { Year = currentYear };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    private class TestModel
    {
        [ValidYear(ErrorMessage = "The year must be between 2000 and the current year.")]
        public int? Year { get; set; }
    }
}

public class ValidEndYearAttributeTests
{
    [Fact]
    [Description("Validates that an end year greater than the start year succeeds.")]
    public void ReturnsSuccessWhenEndYearIsValid()
    {
        // Arrange
        var model = new TestModel { StartYear = 2020, EndYear = 2021 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that an end year equal to the start year succeeds.")]
    public void ReturnsSuccessWhenEndYearIsEqualToStartYear()
    {
        // Arrange
        var model = new TestModel { StartYear = 2020, EndYear = 2020 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that an end year less than the start year fails.")]
    public void ReturnsErrorWhenEndYearIsLessThanStartYear()
    {
        // Arrange
        var model = new TestModel { StartYear = 2021, EndYear = 2020 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        var endYearError = validationResults.FirstOrDefault(r => r.MemberNames.Contains(nameof(TestModel.EndYear)));
        Assert.NotNull(endYearError);
        Assert.Equal("End year must be greater than or equal to the start year.", endYearError.ErrorMessage);
    }

    [Fact]
    [Description("Validates that a null end year succeeds.")]
    public void ReturnsSuccessWhenEndYearIsNull()
    {
        // Arrange
        var model = new TestModel { StartYear = 2020, EndYear = null };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that an invalid start year property name fails.")]
    public void ReturnsErrorWhenStartYearPropertyIsInvalid()
    {
        // Arrange
        var model = new InvalidTestModel { StartYear = 2020, EndYear = 2021 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        var endYearError = validationResults.FirstOrDefault(r => r.ErrorMessage.Contains("Unknown property: InvalidStartYear"));
        Assert.NotNull(endYearError);
    }

    [Fact]
    [Description("Validates that when start year is null, the validator returns success.")]
    public void ReturnsSuccessWhenStartYearIsNull()
    {
        // Arrange
        var model = new TestModel { StartYear = null, EndYear = 2020 };

        // Act
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    private class TestModel
    {
        public int? StartYear { get; set; }

        [ValidEndYear("StartYear", ErrorMessage = "End year must be greater than or equal to the start year.")]
        public int? EndYear { get; set; }
    }

    private class InvalidTestModel
    {
        public int? StartYear { get; set; }

        // Check an error is raised when an invalid start year property is given
        [ValidEndYear("InvalidStartYear", ErrorMessage = "Unknown property: InvalidStartYear")]
        public int? EndYear { get; set; }
    }
}

public class DisallowStratifiedEstimatorAttributeTests
{
    private class TestModel
    {
        [DisallowStratifiedEstimator]
        public EstimatorMethod Estimator { get; set; }
    }

    [Fact]
    [Description("Validates that a non-StratifiedEstimator value passes validation.")]
    public void ReturnsSuccessWhenEstimatorIsNotStratified()
    {
        // Arrange
        var model = new TestModel { Estimator = EstimatorMethod.RatioEstimatorWithIndicatorFunction };
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);

        // Act
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.True(isValid);
        Assert.Empty(validationResults);
    }

    [Fact]
    [Description("Validates that StratifiedEstimator value fails validation.")]
    public void ReturnsFailureWhenEstimatorIsStratified()
    {
        // Arrange
        var model = new TestModel { Estimator = EstimatorMethod.StratifiedEstimator };
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(model);

        // Act
        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        Assert.Single(validationResults);
        Assert.Equal("Estimator cannot be Stratified Estimator.", validationResults[0].ErrorMessage);
        Assert.Contains(nameof(TestModel.Estimator), validationResults[0].MemberNames);
    }
}
