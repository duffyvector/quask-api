using System.Collections.Generic;

namespace vectorapp.Dynamic.Dtos;

/// <summary>
/// Result of a dynamic query. Items are returned as dictionaries keyed by field name
/// because the caller controls which columns are returned at runtime.
/// </summary>
public class DynamicQueryResult
{
    public int TotalCount { get; set; }

    /// <summary>
    /// Each item is a dictionary of field name → value.
    /// Only the fields requested in DynamicQueryInput.Fields are present.
    /// Cast items to a strongly-typed DTO on the caller side when needed.
    /// </summary>
    public List<Dictionary<string, object>> Items { get; set; } = new();
}
