using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace vectorapp.Configuration.SemanticJson.Helpers;

/// <summary>
/// Utilities for converting values to common JSON types.
/// </summary>
internal static class JsonValueConverter
{
    /// <summary>
    /// Converts a DataRow column value to a JSON-compatible value.
    /// Handles Guid, DateTime, DateTimeOffset, DBNull, and serializable types.
    /// </summary>
    public static JsonNode? ConvertDataValue(object? value)
    {
        if (value == null || value == DBNull.Value)
            return null;

        return value switch
        {
            Guid guid => JsonValue.Create(guid.ToString()),
            DateTime dateTime => JsonValue.Create(dateTime.ToString("O")),
            DateTimeOffset dateTimeOffset => JsonValue.Create(dateTimeOffset.ToString("O")),
            bool b => JsonValue.Create(b),
            byte b => JsonValue.Create((int)b),
            short s => JsonValue.Create(s),
            int i => JsonValue.Create(i),
            long l => JsonValue.Create(l),
            float f => JsonValue.Create(Convert.ToDecimal(f)),
            double d => JsonValue.Create(Convert.ToDecimal(d)),
            decimal d => JsonValue.Create(d),
            string s => JsonValue.Create(s),
            _ => JsonSerializer.SerializeToNode(value, value.GetType())
        };
    }
}

/// <summary>
/// Helper for converting JsonNode values to decimal for calculations.
/// </summary>
internal static class NumericConverter
{
    /// <summary>
    /// Converts a JsonNode to decimal for arithmetic operations.
    /// Returns null if conversion is not possible.
    /// </summary>
    public static decimal? ToDecimal(JsonNode? node)
    {
        if (node == null)
            return null;

        if (node is not JsonValue value)
            return null;

        // Try each numeric type
        if (value.TryGetValue<decimal>(out var d))
            return d;

        if (value.TryGetValue<long>(out var l))
            return l;

        if (value.TryGetValue<int>(out var i))
            return i;

        if (value.TryGetValue<double>(out var dbl))
            return Convert.ToDecimal(dbl);

        if (value.TryGetValue<float>(out var f))
            return Convert.ToDecimal(f);

        return null;
    }
}
