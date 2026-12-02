using System.Text.Json.Nodes;

namespace vectorapp.Configuration.SemanticJson.Definitions;

/// <summary>
/// Represents a filter condition for aggregates or array source filtering.
/// Example: field="sales.current", operator=">", value=0
/// </summary>
public sealed class FilterDefinition
{
    /// <summary>
    /// Field path to filter on (dot-separated).
    /// Example: "sales.current"
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Comparison operator: =, ==, !=, >, >=, <, <=, in, notIn, isNull, isNotNull
    /// </summary>
    public string Operator { get; set; } = string.Empty;

    /// <summary>
    /// Filter value. For 'in' or 'notIn', this should be an array.
    /// </summary>
    public JsonNode? Value { get; set; }
}
