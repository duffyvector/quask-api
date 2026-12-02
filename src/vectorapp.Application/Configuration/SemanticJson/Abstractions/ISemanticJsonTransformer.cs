using System;
using System.Data;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using vectorapp.Configuration.SemanticJson.Definitions;

namespace vectorapp.Configuration.SemanticJson.Abstractions;

/// <summary>
/// Service for transforming a DataSet into semantic JSON using a definition.
/// </summary>
public interface ISemanticJsonTransformer
{
    /// <summary>
    /// Transforms a DataSet into semantic JSON using the provided definition.
    /// </summary>
    /// <param name="dataSet">Source data set with one or more DataTables.</param>
    /// <param name="definitionJson">JSON string containing the semantic definition.</param>
    /// <returns>The generated JsonNode (typically a JsonObject at the root).</returns>
    JsonNode Transform(DataSet dataSet, string definitionJson);

    /// <summary>
    /// Transforms a DataSet into semantic JSON using the provided definition.
    /// </summary>
    /// <param name="dataSet">Source data set with one or more DataTables.</param>
    /// <param name="definition">Parsed semantic definition.</param>
    /// <returns>The generated JsonNode (typically a JsonObject at the root).</returns>
    JsonNode Transform(DataSet dataSet, SemanticDefinition definition);

    /// <summary>
    /// Asynchronously transforms a DataSet into semantic JSON.
    /// </summary>
    /// <param name="dataSet">Source data set with one or more DataTables.</param>
    /// <param name="definitionJson">JSON string containing the semantic definition.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The generated JsonNode.</returns>
    Task<JsonNode> TransformAsync(
        DataSet dataSet,
        string definitionJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously transforms a DataSet into semantic JSON.
    /// </summary>
    /// <param name="dataSet">Source data set with one or more DataTables.</param>
    /// <param name="definition">Parsed semantic definition.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The generated JsonNode.</returns>
    Task<JsonNode> TransformAsync(
        DataSet dataSet,
        SemanticDefinition definition,
        CancellationToken cancellationToken = default);
}
