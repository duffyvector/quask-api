using System;
using System.Text.Json.Nodes;
using vectorapp.Configuration.SemanticJson.Definitions;
using vectorapp.Configuration.SemanticJson.Exceptions;
using vectorapp.Configuration.SemanticJson.Helpers;

namespace vectorapp.Configuration.SemanticJson.Execution;

/// <summary>
/// Evaluates filter conditions on JSON nodes.
/// </summary>
internal static class SemanticFilterEvaluator
{
    /// <summary>
    /// Evaluates a filter condition against a JSON node.
    /// </summary>
    public static bool EvaluateFilter(JsonNode? item, FilterDefinition filter)
    {
        if (item == null || filter == null)
            return false;

        var fieldValue = JsonPathHelper.GetNodeByPath(item, filter.Field);

        return filter.Operator?.ToLowerInvariant() switch
        {
            "=" or "==" => JsonNodesEqual(fieldValue, filter.Value),
            "!=" => !JsonNodesEqual(fieldValue, filter.Value),
            ">" => CompareNumeric(fieldValue, filter.Value) > 0,
            ">=" => CompareNumeric(fieldValue, filter.Value) >= 0,
            "<" => CompareNumeric(fieldValue, filter.Value) < 0,
            "<=" => CompareNumeric(fieldValue, filter.Value) <= 0,
            "in" => IsInArray(fieldValue, filter.Value),
            "notin" => !IsInArray(fieldValue, filter.Value),
            "isnull" => fieldValue == null,
            "isnotnull" => fieldValue != null,
            _ => throw new SemanticAggregateException(
                $"Unknown filter operator '{filter.Operator}'.")
        };
    }

    private static bool JsonNodesEqual(JsonNode? a, JsonNode? b)
    {
        if (a == null && b == null)
            return true;

        if (a == null || b == null)
            return false;

        return a.ToJsonString() == b.ToJsonString();
    }

    private static int CompareNumeric(JsonNode? a, JsonNode? b)
    {
        var numA = NumericConverter.ToDecimal(a);
        var numB = NumericConverter.ToDecimal(b);

        if (!numA.HasValue && !numB.HasValue)
            return 0;

        if (!numA.HasValue)
            return -1;

        if (!numB.HasValue)
            return 1;

        return numA.Value.CompareTo(numB.Value);
    }

    private static bool IsInArray(JsonNode? value, JsonNode? arrayNode)
    {
        if (value == null || arrayNode is not JsonArray array)
            return false;

        foreach (var item in array)
        {
            if (JsonNodesEqual(value, item))
                return true;
        }

        return false;
    }
}
