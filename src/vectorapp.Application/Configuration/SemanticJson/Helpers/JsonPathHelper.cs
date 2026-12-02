using System;
using System.Text.Json.Nodes;
using vectorapp.Configuration.SemanticJson.Exceptions;

namespace vectorapp.Configuration.SemanticJson.Helpers;

/// <summary>
/// Helper for resolving and setting values in JSON using dot-separated paths.
/// </summary>
internal static class JsonPathHelper
{
    /// <summary>
    /// Resolves a dot-separated path in a JSON node.
    /// Example: "summary.totalCurrentSales" resolves through nested objects.
    /// </summary>
    /// <param name="root">Root JSON node to start resolving from.</param>
    /// <param name="path">Dot-separated path (e.g., "summary.totalCurrentSales").</param>
    /// <returns>The resolved JsonNode, or null if not found.</returns>
    public static JsonNode? GetNodeByPath(JsonNode? root, string path)
    {
        if (root == null || string.IsNullOrWhiteSpace(path))
            return null;

        JsonNode? current = root;

        foreach (string part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current is not JsonObject obj)
                return null;

            if (!obj.TryGetPropertyValue(part, out current))
                return null;
        }

        return current;
    }

    /// <summary>
    /// Sets a JSON value at a dot-separated path.
    /// Creates intermediate objects as needed.
    /// </summary>
    /// <param name="root">Root JSON object.</param>
    /// <param name="path">Dot-separated path (e.g., "summary.totalCurrentSales").</param>
    /// <param name="value">Value to set.</param>
    public static void SetNodeByPath(JsonObject root, string path, JsonNode? value)
    {
        if (root == null || string.IsNullOrWhiteSpace(path))
            return;

        var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return;

        // Navigate to parent
        JsonObject current = root;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            string part = parts[i];

            if (!current.TryGetPropertyValue(part, out JsonNode? node))
            {
                node = new JsonObject();
                current[part] = node;
            }

            if (node is not JsonObject obj)
            {
                // Path conflict: can't navigate through non-object
                throw new SemanticReferenceException(
                    $"Path '{path}' contains a non-object intermediate node at '{part}'.");
            }

            current = obj;
        }

        // Set final value
        current[parts[^1]] = value;
    }
}
