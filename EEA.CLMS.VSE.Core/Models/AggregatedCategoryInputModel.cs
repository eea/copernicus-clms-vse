using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace EEA.CLMS.VSE.Core.Models
{
    /// <summary>
    /// An aggregation of one or more categorical values.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public class AggregatedCategoryInputModel
    {
        public string DisplayName { get; set; } = string.Empty;

        public List<int> Values { get; set; } = new();

        // UI-only helper, we don't store this in the database
        [JsonIgnore]
        public string PendingValue { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;
    }
}
