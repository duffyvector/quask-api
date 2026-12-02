using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.SemanticJson.Definitions;

/// <summary>
/// Root semantic transformation definition.
/// Describes the structure and transformation of data from a DataSet into semantic JSON.
/// </summary>
public sealed class SemanticDefinition
{
    /// <summary>
    /// Name of the semantic definition (e.g., "MarketingPerformance").
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Version of the definition (e.g., "1.0").
    /// </summary>
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Root output node definition.
    /// This defines the structure of the entire output JSON document.
    /// </summary>
    public SemanticNodeDefinition Output { get; set; } = new();
}
