using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace vectorapp.Configuration.SemanticJson.Api;

/// <summary>
/// Request model for semantic JSON transformation API.
/// Accepts a transformation definition and table data.
/// </summary>
public sealed class SemanticTransformRequest
{
    /// <summary>
    /// Semantic transformation definition (as JSON or parsed object).
    /// </summary>
    public JsonNode Definition { get; set; } = default!;

    /// <summary>
    /// Source tables with row data.
    /// </summary>
    public List<SemanticTableInput> Tables { get; set; } = new();
}

/// <summary>
/// Represents a single table with row data for transformation.
/// </summary>
public sealed class SemanticTableInput
{
    /// <summary>
    /// Table name (must match the name used in the definition).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Row data as list of key-value dictionaries.
    /// Keys are column names, values are JSON-serializable data.
    /// </summary>
    public List<Dictionary<string, JsonNode?>> Rows { get; set; } = new();
}

/// <summary>
/// Response model for semantic JSON transformation API.
/// Contains the transformed result and optional metadata.
/// </summary>
public sealed class SemanticTransformResponse
{
    /// <summary>
    /// Transformed semantic JSON result.
    /// </summary>
    public JsonNode? Result { get; set; }

    /// <summary>
    /// Success indicator.
    /// </summary>
    public bool Success { get; set; } = true;

    /// <summary>
    /// Error message if transformation failed.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Definition path where error occurred (if any).
    /// </summary>
    public string? ErrorPath { get; set; }
}
