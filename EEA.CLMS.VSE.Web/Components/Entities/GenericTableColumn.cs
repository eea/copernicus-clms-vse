using System.Diagnostics.CodeAnalysis;
using EEA.CLMS.VSE.Core;

namespace EEA.CLMS.VSE.Web.Components.Entities;

[ExcludeFromCodeCoverage]
public class GenericTableColumn
{
    public string PropertyName { get; set; }

    /// <summary>
    /// Default to empty if no DisplayName provided
    /// </summary>
    public string DisplayName { get; set; } = "";

    public GenericTableColumnType ColumnType { get; set; }

    /// <summary>
    /// Uses a boolean property on the model to determine if a given cell should be disabled
    /// </summary>
    public string FieldDisabledPropertyName { get; set; }

    public bool AllowSorting { get; set; } = false;
    public bool AllowFiltering { get; set; } = false;
    public Type? EnumColumnType { get; set; }
}
