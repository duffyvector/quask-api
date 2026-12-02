using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace vectorapp.Configuration.SemanticJson.Definitions;

/// <summary>
/// Defines a single semantic node in the transformation definition.
/// Supports object, array, value, aggregate, and expression node types.
/// </summary>
public sealed class SemanticNodeDefinition
{
    /// <summary>
    /// Node type: object, array, value, aggregate, or expression.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    // ===== Value / Array source =====
    /// <summary>
    /// For value nodes: source column name from current DataRow.
    /// For array nodes: source table name or "$default" for Tables[0].
    /// </summary>
    public string? Source { get; set; }

    // ===== Object properties =====
    /// <summary>
    /// For object nodes: dictionary of property name to semantic node definition.
    /// </summary>
    public Dictionary<string, SemanticNodeDefinition>? Properties { get; set; }

    // ===== Array item definition =====
    /// <summary>
    /// For array nodes: defines the structure of each array item.
    /// </summary>
    public SemanticNodeDefinition? Item { get; set; }

    // ===== Aggregate =====
    /// <summary>
    /// For aggregate nodes: the aggregate function (sum, count, average, min, max, first, last, countDistinct).
    /// </summary>
    public string? Function { get; set; }

    /// <summary>
    /// For aggregate nodes: path to the array to aggregate (e.g., "rows").
    /// </summary>
    public string? From { get; set; }

    /// <summary>
    /// For aggregate nodes: path within each array item to select for aggregation (e.g., "sales.current").
    /// If null, the entire item is selected.
    /// </summary>
    public string? Select { get; set; }

    /// <summary>
    /// For aggregate nodes: optional filter condition on array items.
    /// </summary>
    public FilterDefinition? Where { get; set; }

    // ===== Expression =====
    /// <summary>
    /// For expression nodes: the operator (add, subtract, multiply, divide, percentChange, coalesce).
    /// </summary>
    public string? Operator { get; set; }

    /// <summary>
    /// For expression nodes: left operand.
    /// </summary>
    public ExpressionOperand? Left { get; set; }

    /// <summary>
    /// For expression nodes: right operand.
    /// </summary>
    public ExpressionOperand? Right { get; set; }

    // ===== Optional metadata / behavior =====
    /// <summary>
    /// Format hint for the value (e.g., "currency"). Treated as metadata in version 1.
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Number of decimal places to round to.
    /// </summary>
    public int? Round { get; set; }

    /// <summary>
    /// Value to use if source is null/DBNull.
    /// </summary>
    public JsonNode? NullValue { get; set; }

    /// <summary>
    /// Value to return on division by zero.
    /// </summary>
    public JsonNode? ZeroDivision { get; set; }

    /// <summary>
    /// Literal value (for constant nodes).
    /// Either Source or Value should be set, not both.
    /// </summary>
    public JsonNode? Value { get; set; }
}
