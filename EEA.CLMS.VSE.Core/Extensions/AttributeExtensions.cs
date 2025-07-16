using System.ComponentModel.DataAnnotations;

namespace EEA.CLMS.VSE.Core.Extensions;

public class ConditionalRequiredAttribute : ValidationAttribute
{
    private readonly string _conditionPropertyName;
    private readonly bool _conditionValue;

    /// <summary>
    /// Creates a custom validation attribute that will only set the attribute as 'Required' if another property has the given
    /// conditionValue.
    /// E.g. set this attribute through: [ConditionalRequired("IsUsingInternalVseService", false, ErrorMessage = "Please enter
    /// the external secret.")]
    /// </summary>
    /// <param name="conditionPropertyName">The name of the property to check.</param>
    /// <param name="conditionValue">The boolean value that property must have to require validation.</param>
    public ConditionalRequiredAttribute(string conditionPropertyName, bool conditionValue)
    {
        _conditionPropertyName = conditionPropertyName;
        _conditionValue = conditionValue;
    }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        // Get the property to check
        var conditionProperty = validationContext.ObjectType.GetProperty(_conditionPropertyName);

        // Get the value of the property
        bool conditionValue = (bool)conditionProperty.GetValue(validationContext.ObjectInstance);

        // If the property has the expected boolean value and the field value is missing or empty, show an error message
        // This simulates the Required attribute but only when the property has the expected value
        // Providing the MemberName allows Blazor to highlight the corresponding input field and display the error message
        if (conditionValue == _conditionValue && string.IsNullOrWhiteSpace(value?.ToString()))
        {
            // If an ErrorMessage isn't provided by the ValidationAttribute parent, set our own error message
            string errorMessage = ErrorMessage ?? $"The field {validationContext.DisplayName} is required.";
            return new ValidationResult(errorMessage, new[] { validationContext.MemberName });
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Validates that the specified value is a year between 2000 and the current year.
/// </summary>
/// <param name="value">The year being validated.</param>
/// <param name="validationContext">Provides context of the validation.</param>
public class ValidYearAttribute : ValidationAttribute
{
    private const int MinYear = 2000;

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        // If the start year is required, the Required attribute should be used alongside this validator.
        // This validator does not enforce the presence of a value, it only validates the value if present.
        // So, return success if not present.
        if (value == null)
        {
            return ValidationResult.Success;
        }

        int year = (int)value;
        int currentYear = DateTime.UtcNow.Year;

        if (year < MinYear || year > currentYear)
        {
            string errorMessage = ErrorMessage ?? $"The field {validationContext.DisplayName} must be between {MinYear} and {currentYear}.";
            return new ValidationResult(errorMessage, new[] { validationContext.MemberName });
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Validates that the end year is greater than or equal to the start year.
/// </summary>
/// <param name="value">The year being validated.</param>
/// <param name="validationContext">Provides context of the validation.</param>
public class ValidEndYearAttribute : ValidationAttribute
{
    private readonly string _startYearPropertyName;

    public ValidEndYearAttribute(string startYearPropertyName)
    {
        _startYearPropertyName = startYearPropertyName;
    }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var startYearProperty = validationContext.ObjectType.GetProperty(_startYearPropertyName);
        if (startYearProperty == null)
        {
            return new ValidationResult($"Unknown property: {_startYearPropertyName}");
        }

        // If the start year is required, the Required attribute should be used alongside this validator.
        // This validator does not enforce the presence of a value, it only validates the value if present.
        // So, return success if not present.
        object? startYearValue = startYearProperty.GetValue(validationContext.ObjectInstance, null);
        if (startYearValue == null)
        {
            return ValidationResult.Success;
        }

        int startYear = (int)startYearValue;

        if (value != null)
        {
            int endYear = (int)value;

            if (endYear < startYear)
            {
                string errorMessage = ErrorMessage ?? "End year must be greater than or equal to the start year.";
                return new ValidationResult(errorMessage, new[] { validationContext.MemberName });
            }
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Prevents selection of StratifiedEstimator option.
/// A temporary limitation until the worker changes are merged into master.
/// </summary>
public class DisallowStratifiedEstimatorAttribute : ValidationAttribute
{
    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        if (value is EstimatorMethod estimator && estimator == EstimatorMethod.StratifiedEstimator)
        {
            string errorMessage = ErrorMessage ?? $"{validationContext.DisplayName} cannot be Stratified Estimator.";
            return new ValidationResult(errorMessage, new[] { validationContext.MemberName });
        }

        return ValidationResult.Success;
    }
}
