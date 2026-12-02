using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json.Nodes;
using vectorapp.Configuration.SemanticJson.Definitions;

namespace vectorapp.Configuration.SemanticJson.Execution;

/// <summary>
/// Execution state container for semantic transformation.
/// Holds the DataSet, root output JSON object, and deferred nodes.
/// </summary>
internal sealed class SemanticTransformationContext
{
    /// <summary>
    /// Source DataSet being transformed.
    /// </summary>
    public DataSet DataSet { get; }

    /// <summary>
    /// Root output JSON object being built.
    /// </summary>
    public JsonObject Root { get; }

    /// <summary>
    /// Deferred aggregate nodes to be resolved in Pass 2.
    /// </summary>
    public List<DeferredNode> Aggregates { get; } = new();

    /// <summary>
    /// Deferred expression nodes to be resolved in Pass 3.
    /// </summary>
    public List<DeferredNode> Expressions { get; } = new();

    /// <summary>
    /// Definition path stack for error reporting.
    /// </summary>
    public Stack<string> DefinitionPathStack { get; } = new();

    public SemanticTransformationContext(DataSet dataSet)
    {
        DataSet = dataSet ?? throw new ArgumentNullException(nameof(dataSet));
        Root = new JsonObject();
    }

    /// <summary>
    /// Gets the current definition path for error reporting.
    /// </summary>
    public string GetCurrentPath()
    {
        if (DefinitionPathStack.Count == 0)
            return "root";

        var parts = new List<string>(DefinitionPathStack.Count);
        foreach (var part in DefinitionPathStack)
        {
            parts.Insert(0, part);
        }

        return string.Join(".", parts);
    }
}

/// <summary>
/// Represents a node that is deferred for later evaluation.
/// Used for aggregates and expressions that depend on previously computed values.
/// </summary>
internal sealed class DeferredNode
{
    /// <summary>
    /// Path in the output JSON where this node's result should be placed (dot-separated).
    /// Example: "summary.totalCurrentSales"
    /// </summary>
    public string OutputPath { get; set; } = string.Empty;

    /// <summary>
    /// The semantic node definition to evaluate.
    /// </summary>
    public SemanticNodeDefinition Definition { get; set; } = new();

    /// <summary>
    /// Definition path for error reporting.
    /// </summary>
    public string DefinitionPath { get; set; } = string.Empty;
}

/// <summary>
/// Execution context for evaluating a single node.
/// Includes transformation state and current row context.
/// </summary>
internal sealed class NodeExecutionContext
{
    /// <summary>
    /// Transformation context with state and root JSON.
    /// </summary>
    public SemanticTransformationContext Transformation { get; }

    /// <summary>
    /// Current DataRow being processed (for value node evaluation).
    /// Null when processing non-array nodes or aggregate/expression contexts.
    /// </summary>
    public DataRow? CurrentRow { get; }

    public NodeExecutionContext(
        SemanticTransformationContext transformation,
        DataRow? currentRow = null)
    {
        Transformation = transformation ?? throw new ArgumentNullException(nameof(transformation));
        CurrentRow = currentRow;
    }
}
