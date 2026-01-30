using System.ComponentModel.DataAnnotations;
using EEA.CLMS.VSE.Core.Models;

namespace EEA.CLMS.VSE.Core.Validation.Jobs;

public class JobInputModelValidator : IJobInputModelValidator
{
    public IReadOnlyList<ValidationResult> Validate(JobInputModel model)
    {
        var results = new List<ValidationResult>();

        // Bin boundaries validation
        if (model.IsBinInputRequired && model.BinBoundaries.Count < 2)
        {
            results.Add(new ValidationResult(
                "At least two bin boundaries are required.",
                new[] { nameof(JobInputModel.BinBoundaries) }));
        }

        if (model.BinBoundaries.Any() && !AreBinsAscending(model.BinBoundaries))
        {
            results.Add(new ValidationResult(
                "Bin boundaries must be in ascending order.",
                new[] { nameof(JobInputModel.BinBoundaries) }));
        }

        // Aggregated categories validation
        if (model.IsAggregatedCategoryInputRequired)
        {
            if (model.AggregatedCategories.Any(category => string.IsNullOrWhiteSpace(category.DisplayName)))
            {
                results.Add(new ValidationResult(
                    "All aggregated classes must have a name.",
                    new[] { nameof(JobInputModel.AggregatedCategories) }));
            }

            var duplicateNames = model.AggregatedCategories
                .Where(category => !string.IsNullOrWhiteSpace(category.DisplayName))
                .GroupBy(category => category.DisplayName.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            if (duplicateNames.Any())
            {
                results.Add(new ValidationResult(
                    $"Aggregated class names must be unique: {string.Join(", ", duplicateNames)}",
                    new[] { nameof(JobInputModel.AggregatedCategories) }));
            }

            if (model.AggregatedCategories.Any(category => !category.Values.Any()))
            {
                results.Add(new ValidationResult(
                    "All aggregated classes must contain at least one value.",
                    new[] { nameof(JobInputModel.AggregatedCategories) }));
            }

            var duplicateValues = model.AggregatedCategories
                .SelectMany(category => category.Values)
                .GroupBy(value => value)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();

            if (duplicateValues.Any())
            {
                results.Add(new ValidationResult(
                    $"Category values cannot appear in more than one aggregated class: {string.Join(", ", duplicateValues)}",
                    new[] { nameof(JobInputModel.AggregatedCategories) }));
            }
        }

        return results;
    }

    private static bool AreBinsAscending(List<decimal> bins)
    {
        for (int i = 1; i < bins.Count; i++)
        {
            if (bins[i] <= bins[i - 1])
            {
                return false;
            }
        }

        return true;
    }
}
