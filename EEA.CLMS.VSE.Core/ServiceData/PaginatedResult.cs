using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.ServiceData;

/// <summary>
/// Represents a paginated result for a collection of generic items.
/// </summary>
/// <typeparam name="T">The type of the items in the paginated result.</typeparam>
[ExcludeFromCodeCoverage]
public class PaginatedResult<T>
{
    /// <summary>
    /// The collection of items for the current page.
    /// </summary>
    public List<T> Items { get; set; }

    /// <summary>
    /// The total number of items across all pages.
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// The current page number.
    /// </summary>
    public int CurrentPage { get; set; }

    /// <summary>
    /// The number of items per page.
    /// </summary>
    public int PageSize { get; set; }
}
