using EEA.CLMS.VSE.Core.Models;
using EEA.CLMS.VSE.Core.Validation.Jobs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EEA.CLMS.VSE.Core.Tests.Validation.Jobs;

public class JobInputModelValidatorTests
{
    private readonly JobInputModelValidator _validator = new();
    private static JobInputModel CreateValidModel()
    {
        return new JobInputModel
        {
            // Bin inputs
            IsBinInputRequired = false,
            BinBoundaries = new List<decimal> { 0m, 1m },

            // Aggregated categories inputs
            IsAggregatedCategoryInputRequired = false,
            AggregatedCategories = new List<AggregatedCategoryInputModel>()
        };
    }

    public class ValidateTests : JobInputModelValidatorTests
    {
        [Fact]
        public void TestReturnsNoErrorsWhenModelIsValid()
        {
            var model = CreateValidModel();

            var results = _validator.Validate(model);

            Assert.Empty(results);
        }

        [Fact]
        public void TestReturnsErrorWhenBinInputRequiredAndLessThanTwoBoundaries()
        {
            var model = CreateValidModel();
            model.IsBinInputRequired = true;
            model.BinBoundaries = new List<decimal> { 10m };

            var results = _validator.Validate(model);

            Assert.Contains(results, r => r.ErrorMessage == "At least two bin boundaries are required.");
        }

        [Fact]
        public void TestReturnsErrorWhenBinBoundariesAreNotAscending()
        {
            var model = CreateValidModel();
            model.BinBoundaries = new List<decimal> { 0m, 10m, 5m };

            var results = _validator.Validate(model);

            Assert.Contains(results, r => r.ErrorMessage == "Bin boundaries must be in ascending order.");
        }

        [Fact]
        public void TestReturnsErrorWhenAggregatedClassNameIsMissing()
        {
            var model = CreateValidModel();
            model.IsAggregatedCategoryInputRequired = true;
            model.AggregatedCategories = new List<AggregatedCategoryInputModel>
            {
                new() { DisplayName = "  ", Values = new List<int> { 1 } }
            };

            var results = _validator.Validate(model);

            Assert.Contains(results, r => r.ErrorMessage == "All aggregated classes must have a name.");
        }

        [Fact]
        public void TestReturnsErrorWhenAggregatedClassNamesAreNotUnique()
        {
            var model = CreateValidModel();
            model.IsAggregatedCategoryInputRequired = true;
            model.AggregatedCategories = new List<AggregatedCategoryInputModel>
            {
                new() { DisplayName = "Class 1", Values = new List<int> { 1 } },
                new() { DisplayName = " Class 1 ", Values = new List<int> { 2 } }
            };

            var results = _validator.Validate(model);

            Assert.Contains(results, r => r.ErrorMessage == "Aggregated class names must be unique: Class 1");
        }

        [Fact]
        public void TestReturnsErrorWhenAggregatedClassHasNoValues()
        {
            var model = CreateValidModel();
            model.IsAggregatedCategoryInputRequired = true;
            model.AggregatedCategories = new List<AggregatedCategoryInputModel>
            {
                new() { DisplayName = "Class 1", Values = new List<int>() }
            };

            var results = _validator.Validate(model);

            Assert.Contains(results, r => r.ErrorMessage == "All aggregated classes must contain at least one value.");
        }

        [Fact]
        public void TestReturnsErrorWhenAggregatedValuesAppearInMoreThanOneClass()
        {
            var model = CreateValidModel();
            model.IsAggregatedCategoryInputRequired = true;
            model.AggregatedCategories = new List<AggregatedCategoryInputModel>
            {
                new() { DisplayName = "Class 1", Values = new List<int> { 1, 2 } },
                new() { DisplayName = "Class 2", Values = new List<int> { 2, 3 } }
            };

            var results = _validator.Validate(model);

            Assert.Contains(results, r =>
                r.ErrorMessage == "Category values cannot appear in more than one aggregated class: 2");
        }
    }
}
