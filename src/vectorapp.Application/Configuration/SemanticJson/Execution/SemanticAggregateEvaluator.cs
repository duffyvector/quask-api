using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using vectorapp.Configuration.SemanticJson.Definitions;
using vectorapp.Configuration.SemanticJson.Exceptions;
using vectorapp.Configuration.SemanticJson.Helpers;

namespace vectorapp.Configuration.SemanticJson.Execution;

/// <summary>
/// Evaluates aggregate functions on JSON arrays.
/// </summary>
internal static class SemanticAggregateEvaluator
{
    /// <summary>
    /// Evaluates an aggregate node against the root JSON object.
    /// </summary>
    public static JsonNode? EvaluateAggregate(
        JsonObject root,
        SemanticNodeDefinition definition,
        string definitionPath)
    {
        if (string.IsNullOrWhiteSpace(definition.From))
        {
            throw new SemanticAggregateException(
                "Aggregate 'from' property is required.",
                definitionPath);
        }

        JsonNode? sourceNode = JsonPathHelper.GetNodeByPath(root, definition.From);

        if (sourceNode is not JsonArray array)
        {
            throw new SemanticAggregateException(
                $"Aggregate source '{definition.From}' does not resolve to a JSON array.",
                definitionPath);
        }

        // Filter array items if where clause is present
        IEnumerable<JsonNode?> items = array;

        if (definition.Where != null)
        {
            items = items.Where(item => SemanticFilterEvaluator.EvaluateFilter(item, definition.Where));
        }

        // Select the values to aggregate
        List<JsonNode?> selectedValues = items
            .Select(item =>
                string.IsNullOrWhiteSpace(definition.Select)
                    ? item
                    : JsonPathHelper.GetNodeByPath(item, definition.Select!))
            .ToList();

        string function = definition.Function?.ToLowerInvariant()
            ?? throw new SemanticAggregateException(
                "Aggregate function is required.",
                definitionPath);

        return function switch
        {
            "sum" => AggregateSum(selectedValues),
            "count" => JsonValue.Create(selectedValues.Count),
            "average" or "avg" => AggregateAverage(selectedValues),
            "min" => AggregateMin(selectedValues),
            "max" => AggregateMax(selectedValues),
            "first" => selectedValues.FirstOrDefault()?.DeepClone(),
            "last" => selectedValues.LastOrDefault()?.DeepClone(),
            "countdistinct" => AggregateCountDistinct(selectedValues),
            _ => throw new SemanticAggregateException(
                $"Unknown aggregate function '{definition.Function}'.",
                definitionPath)
        };
    }

    private static JsonNode? AggregateSum(List<JsonNode?> values)
    {
        var sum = values
            .Select(NumericConverter.ToDecimal)
            .Where(x => x.HasValue)
            .Sum(x => x!.Value);

        return JsonValue.Create(sum);
    }

    private static JsonNode? AggregateAverage(List<JsonNode?> values)
    {
        var numbers = values
            .Select(NumericConverter.ToDecimal)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .ToList();

        return numbers.Count == 0
            ? null
            : JsonValue.Create(numbers.Average());
    }

    private static JsonNode? AggregateMin(List<JsonNode?> values)
    {
        var numbers = values
            .Select(NumericConverter.ToDecimal)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .ToList();

        return numbers.Count == 0
            ? null
            : JsonValue.Create(numbers.Min());
    }

    private static JsonNode? AggregateMax(List<JsonNode?> values)
    {
        var numbers = values
            .Select(NumericConverter.ToDecimal)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .ToList();

        return numbers.Count == 0
            ? null
            : JsonValue.Create(numbers.Max());
    }

    private static JsonNode? AggregateCountDistinct(List<JsonNode?> values)
    {
        int count = values
            .Where(x => x != null)
            .Select(x => x!.ToJsonString())
            .Distinct(StringComparer.Ordinal)
            .Count();

        return JsonValue.Create(count);
    }
}
