using System;
using System.Collections.Generic;
using System.Text.Json;
using Abp.UI;

namespace vectorapp.Configuration.Helpers;

/// <summary>
/// Helper class for managing ExportJob context arrays
/// Provides methods to serialize/deserialize context dictionaries and merge them into queries
/// </summary>
public static class ExportJobContextHelper
{
    /// <summary>
    /// Parses a JSON context array string into a Dictionary&lt;string, string&gt;
    /// Supports both object format {key: value} and array of objects [{key: value}, {key: value}]
    /// </summary>
    /// <param name="contextArrayJson">JSON string representing context variables</param>
    /// <returns>Dictionary of context variables, or empty dictionary if null/empty</returns>
    /// <exception cref="UserFriendlyException">Thrown if JSON is invalid</exception>
    public static Dictionary<string, string> ParseContextArray(string contextArrayJson)
    {
        if (string.IsNullOrWhiteSpace(contextArrayJson) || contextArrayJson == "[]")
        {
            return new Dictionary<string, string>();
        }

        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var trimmed = contextArrayJson.Trim();

            // Check if it's an array format: [{...}, {...}]
            if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                // Deserialize as array of objects
                var arrayOfObjects = JsonSerializer.Deserialize<Dictionary<string, string>[]>(trimmed, options);

                if (arrayOfObjects == null || arrayOfObjects.Length == 0)
                {
                    return new Dictionary<string, string>();
                }

                // Merge all objects in the array into a single dictionary
                var merged = new Dictionary<string, string>();
                foreach (var obj in arrayOfObjects)
                {
                    if (obj != null)
                    {
                        foreach (var kvp in obj)
                        {
                            // Later entries override earlier ones with the same key
                            merged[kvp.Key] = kvp.Value;
                        }
                    }
                }
                return merged;
            }
            else
            {
                // Deserialize as object format
                var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(trimmed, options);
                return dict ?? new Dictionary<string, string>();
            }
        }
        catch (JsonException ex)
        {
            throw new UserFriendlyException(
                $"Invalid JSON format in ContextArray: {ex.Message}. " +
                $"Expected either object format {{\"key\": \"value\"}} or array format [{{\"key\": \"value\"}}]",
                ex);
        }
    }

    /// <summary>
    /// Converts a Dictionary&lt;string, string&gt; into a JSON context array string
    /// </summary>
    /// <param name="contextDict">Dictionary of context variables</param>
    /// <returns>JSON string representation</returns>
    public static string SerializeContextArray(Dictionary<string, string> contextDict)
    {
        if (contextDict == null || contextDict.Count == 0)
        {
            return null;
        }

        var options = new JsonSerializerOptions { WriteIndented = false };
        return JsonSerializer.Serialize(contextDict, options);
    }

    /// <summary>
    /// Merges context variables into a query string, replacing {{variable}} placeholders
    /// Supports both {{key}} and {{ key }} formats
    /// </summary>
    /// <param name="query">Query template with {{variable}} placeholders</param>
    /// <param name="contextArray">JSON string or Dictionary of context variables</param>
    /// <returns>Query with substituted values</returns>
    public static string MergeContextIntoQuery(string query, string contextArray)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return query;
        }

        var contextDict = ParseContextArray(contextArray);
        return MergeContextIntoQuery(query, contextDict);
    }

    /// <summary>
    /// Merges context variables into a query string, replacing {{variable}} placeholders
    /// Supports both {{key}} and {{ key }} formats
    /// </summary>
    /// <param name="query">Query template with {{variable}} placeholders</param>
    /// <param name="contextDict">Dictionary of context variables</param>
    /// <returns>Query with substituted values</returns>
    public static string MergeContextIntoQuery(string query, Dictionary<string, string> contextDict)
    {
        if (string.IsNullOrWhiteSpace(query) || contextDict == null || contextDict.Count == 0)
        {
            return query;
        }

        var result = query;

        foreach (var kvp in contextDict)
        {
            // Replace {{variable}} format (no spaces)
            var pattern1 = $"{{{{{kvp.Key}}}}}";
            if (result.Contains(pattern1))
            {
                result = result.Replace(pattern1, kvp.Value ?? string.Empty);
            }

            // Replace {{ variable }} format (with spaces)
            var pattern2 = $"{{{{ {kvp.Key} }}}}";
            if (result.Contains(pattern2))
            {
                result = result.Replace(pattern2, kvp.Value ?? string.Empty);
            }
        }

        return result;
    }

    /// <summary>
    /// Combines StartDate, EndDate, and contextArray into a single context dictionary
    /// Useful for passing to Report generation and other agents
    /// Adds individual date components (Year, Month, Day) for flexible date formatting
    /// </summary>
    /// <param name="startDate">Optional start date</param>
    /// <param name="endDate">Optional end date</param>
    /// <param name="contextArrayJson">Optional JSON context array</param>
    /// <returns>Combined dictionary with StartDate, EndDate, date components, and all context variables</returns>
    public static Dictionary<string, string> BuildCombinedContext(
        DateTime? startDate,
        DateTime? endDate,
        string contextArrayJson)
    {
        var combined = new Dictionary<string, string>();

        // Add start date with standard formats and individual components
        if (startDate.HasValue)
        {
            combined["StartDate"] = startDate.Value.ToString("yyyy-MM-dd");
            combined["StartDateFull"] = startDate.Value.ToString("yyyy-MM-dd HH:mm:ss");

            // Add individual date components for start date
            combined["StartDateYear"] = startDate.Value.ToString("yyyy");
            combined["StartDateMonth"] = startDate.Value.ToString("MM");
            combined["StartDateDay"] = startDate.Value.ToString("dd");
        }

        // Add end date with standard formats and individual components
        if (endDate.HasValue)
        {
            combined["EndDate"] = endDate.Value.ToString("yyyy-MM-dd");
            combined["EndDateFull"] = endDate.Value.ToString("yyyy-MM-dd HH:mm:ss");

            // Add individual date components for end date
            combined["EndDateYear"] = endDate.Value.ToString("yyyy");
            combined["EndDateMonth"] = endDate.Value.ToString("MM");
            combined["EndDateDay"] = endDate.Value.ToString("dd");
        }

        // Add context array variables
        var contextDict = ParseContextArray(contextArrayJson);
        foreach (var kvp in contextDict)
        {
            // Don't override date values if they were specified in contextArray
            if (!combined.ContainsKey(kvp.Key))
            {
                combined[kvp.Key] = kvp.Value;
            }
        }

        return combined;
    }

    /// <summary>
    /// Validates that a context array JSON is valid
    /// Supports both object format {key: value} and array format [{key: value}, {key: value}]
    /// </summary>
    /// <param name="contextArrayJson">JSON to validate</param>
    /// <returns>true if valid or empty, false if invalid</returns>
    public static bool IsValidContextArray(string contextArrayJson)
    {
        if (string.IsNullOrWhiteSpace(contextArrayJson))
        {
            return true;
        }

        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var trimmed = contextArrayJson.Trim();

            if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                // Try to deserialize as array
                JsonSerializer.Deserialize<Dictionary<string, string>[]>(trimmed, options);
            }
            else
            {
                // Try to deserialize as object
                JsonSerializer.Deserialize<Dictionary<string, string>>(trimmed, options);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gets a specific context variable value
    /// </summary>
    /// <param name="contextArrayJson">JSON context array</param>
    /// <param name="key">Variable key to retrieve</param>
    /// <param name="defaultValue">Default value if key not found</param>
    /// <returns>Variable value or default if not found</returns>
    public static string GetContextValue(string contextArrayJson, string key, string defaultValue = null)
    {
        var contextDict = ParseContextArray(contextArrayJson);
        return contextDict.TryGetValue(key, out var value) ? value : defaultValue;
    }
}
