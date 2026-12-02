using System;
using System.Collections.Generic;
using System.Text.Json;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Application.Configuration.Utilities;

/// <summary>
/// Utility class for working with prompt attributes and converting them to context dictionaries.
/// </summary>
public static class PromptAttributesHelper
{
    /// <summary>
    /// Converts PromptAttributesDto to a flat dictionary for use in agent logic evaluation.
    /// This enables easy access to attributes in the logic engine's variable context.
    /// </summary>
    public static Dictionary<string, object> ToContextDictionary(PromptAttributesDto attributes)
    {
        if (attributes == null)
        {
            return new Dictionary<string, object>();
        }

        var context = new Dictionary<string, object>();

        // Add metadata
        if (!string.IsNullOrEmpty(attributes.UseCase))
            context["useCase"] = attributes.UseCase;

        if (!string.IsNullOrEmpty(attributes.TenantContext))
            context["tenantContext"] = attributes.TenantContext;

        if (attributes.CreatedAt != default)
            context["attributesCreatedAt"] = attributes.CreatedAt;

        if (!string.IsNullOrEmpty(attributes.RequestId))
            context["requestId"] = attributes.RequestId;

        // Add string attributes with prefix to avoid collisions
        foreach (var kvp in attributes.StringAttributes ?? new Dictionary<string, string>())
        {
            context[$"attr_str_{kvp.Key}"] = kvp.Value;
        }

        // Add numeric attributes
        foreach (var kvp in attributes.NumericAttributes ?? new Dictionary<string, decimal>())
        {
            context[$"attr_num_{kvp.Key}"] = kvp.Value;
        }

        // Add date/time attributes
        foreach (var kvp in attributes.DateTimeAttributes ?? new Dictionary<string, DateTime>())
        {
            context[$"attr_dt_{kvp.Key}"] = kvp.Value;
        }

        // Add boolean attributes
        foreach (var kvp in attributes.BooleanAttributes ?? new Dictionary<string, bool>())
        {
            context[$"attr_bool_{kvp.Key}"] = kvp.Value;
        }

        // Add complex attributes (parse from JSON string)
        foreach (var kvp in attributes.ComplexAttributes ?? new Dictionary<string, string>())
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<object>(kvp.Value);
                context[$"attr_complex_{kvp.Key}"] = parsed;
            }
            catch
            {
                // If JSON parsing fails, store as string
                context[$"attr_complex_{kvp.Key}"] = kvp.Value;
            }
        }

        // Add array attributes (parse from JSON string)
        foreach (var kvp in attributes.ArrayAttributes ?? new Dictionary<string, string>())
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<object>>(kvp.Value);
                context[$"attr_array_{kvp.Key}"] = parsed;
            }
            catch
            {
                // If JSON parsing fails, store as string
                context[$"attr_array_{kvp.Key}"] = kvp.Value;
            }
        }

        return context;
    }

    /// <summary>
    /// Gets a string attribute from the dictionary with optional default value.
    /// </summary>
    public static string GetStringAttribute(Dictionary<string, object> context, string key, string defaultValue = null)
    {
        var fullKey = $"attr_str_{key}";
        if (context.TryGetValue(fullKey, out var value))
        {
            return value?.ToString();
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a numeric attribute from the dictionary with optional default value.
    /// </summary>
    public static decimal? GetNumericAttribute(Dictionary<string, object> context, string key, decimal? defaultValue = null)
    {
        var fullKey = $"attr_num_{key}";
        if (context.TryGetValue(fullKey, out var value))
        {
            if (value is decimal d) return d;
            if (decimal.TryParse(value?.ToString(), out var parsed)) return parsed;
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a date/time attribute from the dictionary with optional default value.
    /// </summary>
    public static DateTime? GetDateTimeAttribute(Dictionary<string, object> context, string key, DateTime? defaultValue = null)
    {
        var fullKey = $"attr_dt_{key}";
        if (context.TryGetValue(fullKey, out var value))
        {
            if (value is DateTime dt) return dt;
            if (DateTime.TryParse(value?.ToString(), out var parsed)) return parsed;
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a boolean attribute from the dictionary with optional default value.
    /// </summary>
    public static bool GetBooleanAttribute(Dictionary<string, object> context, string key, bool defaultValue = false)
    {
        var fullKey = $"attr_bool_{key}";
        if (context.TryGetValue(fullKey, out var value))
        {
            if (value is bool b) return b;
            if (bool.TryParse(value?.ToString(), out var parsed)) return parsed;
        }
        return defaultValue;
    }

    /// <summary>
    /// Gets a complex object attribute from the dictionary.
    /// </summary>
    public static object GetComplexAttribute(Dictionary<string, object> context, string key)
    {
        var fullKey = $"attr_complex_{key}";
        return context.TryGetValue(fullKey, out var value) ? value : null;
    }

    /// <summary>
    /// Gets an array attribute from the dictionary.
    /// </summary>
    public static List<object> GetArrayAttribute(Dictionary<string, object> context, string key)
    {
        var fullKey = $"attr_array_{key}";
        if (context.TryGetValue(fullKey, out var value))
        {
            if (value is List<object> list) return list;
        }
        return null;
    }

    /// <summary>
    /// Gets the use case from the context.
    /// </summary>
    public static string GetUseCase(Dictionary<string, object> context)
    {
        return context.TryGetValue("useCase", out var value) ? value?.ToString() : null;
    }
}
