using System.Text.Json.Nodes;

namespace vectorapp.Configuration.SemanticJson.Definitions;

/// <summary>
/// Represents an operand in an expression.
/// An operand can be a reference to a previously computed value, a literal value, or a nested expression.
/// </summary>
public sealed class ExpressionOperand
{
    /// <summary>
    /// Reference to a previously computed node (dot-separated path).
    /// Example: "summary.totalCurrentSales"
    /// </summary>
    public string? Ref { get; set; }

    /// <summary>
    /// Literal value.
    /// </summary>
    public JsonNode? Value { get; set; }

    /// <summary>
    /// Nested expression definition.
    /// </summary>
    public SemanticNodeDefinition? Expression { get; set; }
}
