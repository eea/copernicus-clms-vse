using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Web.Components.Entities;

[ExcludeFromCodeCoverage]
public class BreadcrumbSegment
{
    public string Name { get; set; }
    public string Uri { get; set; }
    public bool IsCurrentPage { get; set; }
}
