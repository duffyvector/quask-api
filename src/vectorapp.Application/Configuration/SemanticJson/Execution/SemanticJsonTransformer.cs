using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Abp.Logging;
using Castle.Core.Logging;
using vectorapp.Configuration.SemanticJson.Abstractions;
using vectorapp.Configuration.SemanticJson.Definitions;
using vectorapp.Configuration.SemanticJson.Exceptions;
using vectorapp.Configuration.SemanticJson.Helpers;

namespace vectorapp.Configuration.SemanticJson.Execution;

/// <summary>
/// Main semantic JSON transformation engine.
/// Implements three-pass transformation: Pass 1 (structural), Pass 2 (aggregates), Pass 3 (expressions).
/// </summary>
public sealed class SemanticJsonTransformer : ISemanticJsonTransformer
{
    private readonly ISemanticExpressionEvaluator _expressionEvaluator;
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public SemanticJsonTransformer(ISemanticExpressionEvaluator expressionEvaluator)
    {
        _expressionEvaluator = expressionEvaluator ?? throw new ArgumentNullException(nameof(expressionEvaluator));
    }

    public JsonNode Transform(DataSet dataSet, string definitionJson)
    {
        var definition = JsonSerializer.Deserialize<SemanticDefinition>(definitionJson)
            ?? throw new SemanticDefinitionException("Definition JSON is empty or invalid.");

        return Transform(dataSet, definition);
    }

    public JsonNode Transform(DataSet dataSet, SemanticDefinition definition)
    {
        if (dataSet == null)
            throw new ArgumentNullException(nameof(dataSet));

        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        var context = new SemanticTransformationContext(dataSet);

        try
        {
            // Pass 1: Build structural nodes (object, array, value)
            Logger.Debug("Pass 1: Building structural nodes (object, array, value)");
            EvaluateNode(context, new NodeExecutionContext(context), definition.Output, "output");

            // Pass 2: Resolve aggregates
            Logger.Debug($"Pass 2: Resolving {context.Aggregates.Count} aggregate nodes");
            ResolveAggregates(context);

            // Pass 3: Resolve expressions with dependency resolution
            Logger.Debug($"Pass 3: Resolving {context.Expressions.Count} expression nodes");
            ResolveExpressions(context);

            return context.Root;
        }
        catch (SemanticJsonException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SemanticJsonException(
                $"Transformation failed: {ex.Message}",
                context.GetCurrentPath(),
                ex);
        }
    }

    public async Task<JsonNode> TransformAsync(DataSet dataSet, string definitionJson, CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(Transform(dataSet, definitionJson));
    }

    public async Task<JsonNode> TransformAsync(DataSet dataSet, SemanticDefinition definition, CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(Transform(dataSet, definition));
    }

    /// <summary>
    /// Recursively evaluates a semantic node.
    /// </summary>
    private void EvaluateNode(
        SemanticTransformationContext context,
        NodeExecutionContext nodeContext,
        SemanticNodeDefinition definition,
        string outputPath)
    {
        context.DefinitionPathStack.Push(outputPath);

        try
        {
            string nodeType = definition.Type?.ToLowerInvariant() ?? throw new SemanticDefinitionException(
                "Node type is required.",
                context.GetCurrentPath());

            switch (nodeType)
            {
                case "object":
                    EvaluateObjectNode(context, nodeContext, definition, outputPath);
                    break;

                case "array":
                    EvaluateArrayNode(context, nodeContext, definition, outputPath);
                    break;

                case "value":
                    EvaluateValueNode(context, nodeContext, definition, outputPath);
                    break;

                case "aggregate":
                    // Defer aggregate evaluation to Pass 2
                    context.Aggregates.Add(new DeferredNode
                    {
                        OutputPath = outputPath,
                        Definition = definition,
                        DefinitionPath = context.GetCurrentPath()
                    });
                    break;

                case "expression":
                    // Defer expression evaluation to Pass 3
                    context.Expressions.Add(new DeferredNode
                    {
                        OutputPath = outputPath,
                        Definition = definition,
                        DefinitionPath = context.GetCurrentPath()
                    });
                    break;

                default:
                    throw new SemanticDefinitionException(
                        $"Unknown node type '{definition.Type}'.",
                        context.GetCurrentPath());
            }
        }
        finally
        {
            context.DefinitionPathStack.Pop();
        }
    }

    private void EvaluateObjectNode(
        SemanticTransformationContext context,
        NodeExecutionContext nodeContext,
        SemanticNodeDefinition definition,
        string outputPath)
    {
        if (definition.Properties == null || definition.Properties.Count == 0)
        {
            throw new SemanticDefinitionException(
                "Object node requires 'properties' dictionary.",
                context.GetCurrentPath());
        }

        var obj = new JsonObject();
        JsonPathHelper.SetNodeByPath(context.Root, outputPath, obj);

        foreach (var kvp in definition.Properties)
        {
            string propPath = string.IsNullOrEmpty(outputPath)
                ? kvp.Key
                : $"{outputPath}.{kvp.Key}";

            EvaluateNode(context, nodeContext, kvp.Value, propPath);
        }
    }

    private void EvaluateArrayNode(
        SemanticTransformationContext context,
        NodeExecutionContext nodeContext,
        SemanticNodeDefinition definition,
        string outputPath)
    {
        string sourceName = definition.Source ?? "$default";
        DataTable sourceTable = GetSourceTable(context.DataSet, sourceName);

        if (definition.Item == null)
        {
            throw new SemanticDefinitionException(
                "Array node requires 'item' definition.",
                context.GetCurrentPath());
        }

        var array = new JsonArray();
        JsonPathHelper.SetNodeByPath(context.Root, outputPath, array);

        foreach (DataRow row in sourceTable.Rows)
        {
            var itemContext = new NodeExecutionContext(context, row);
            EvaluateNode(context, itemContext, definition.Item, $"{outputPath}[{array.Count}]");

            // Append the last created object to the array
            var lastItem = JsonPathHelper.GetNodeByPath(context.Root, $"{outputPath}[{array.Count}]");
            if (lastItem != null)
            {
                array.Add(lastItem);
            }
        }
    }

    private void EvaluateValueNode(
        SemanticTransformationContext context,
        NodeExecutionContext nodeContext,
        SemanticNodeDefinition definition,
        string outputPath)
    {
        JsonNode? value = null;

        // Check if it's a literal value
        if (definition.Value != null)
        {
            value = definition.Value.DeepClone();
        }
        else if (!string.IsNullOrWhiteSpace(definition.Source) && nodeContext.CurrentRow != null)
        {
            // Get value from DataRow
            var columnName = definition.Source;

            if (!nodeContext.CurrentRow.Table.Columns.Contains(columnName))
            {
                throw new SemanticSourceException(
                    $"Source column '{columnName}' was not found in DataTable '{nodeContext.CurrentRow.Table.TableName}'.",
                    context.GetCurrentPath());
            }

            object? rawValue = nodeContext.CurrentRow[columnName];
            value = JsonValueConverter.ConvertDataValue(rawValue);
        }
        else if (string.IsNullOrWhiteSpace(definition.Source) && definition.Value == null)
        {
            throw new SemanticDefinitionException(
                "Value node requires either 'source' or 'value' property.",
                context.GetCurrentPath());
        }

        // Apply null value replacement if configured
        if (value == null && definition.NullValue != null)
        {
            value = definition.NullValue.DeepClone();
        }

        JsonPathHelper.SetNodeByPath(context.Root, outputPath, value);
    }

    private void ResolveAggregates(SemanticTransformationContext context)
    {
        foreach (var deferred in context.Aggregates)
        {
            Logger.Debug($"Resolving aggregate at {deferred.OutputPath}");

            var result = SemanticAggregateEvaluator.EvaluateAggregate(
                context.Root,
                deferred.Definition,
                deferred.DefinitionPath);

            JsonPathHelper.SetNodeByPath(context.Root, deferred.OutputPath, result);
        }
    }

    private void ResolveExpressions(SemanticTransformationContext context)
    {
        int maxPasses = 100;
        int pass = 0;
        var unresolvedExpressions = new List<DeferredNode>(context.Expressions);

        while (unresolvedExpressions.Count > 0 && pass < maxPasses)
        {
            pass++;
            Logger.Debug($"Expression resolution pass {pass}: {unresolvedExpressions.Count} unresolved");

            var stillUnresolved = new List<DeferredNode>();

            foreach (var deferred in unresolvedExpressions)
            {
                try
                {
                    Logger.Debug($"Resolving expression at {deferred.OutputPath}");

                    var result = _expressionEvaluator.Evaluate(
                        context.Root,
                        deferred.Definition,
                        deferred.DefinitionPath);

                    JsonPathHelper.SetNodeByPath(context.Root, deferred.OutputPath, result);
                }
                catch (SemanticReferenceException)
                {
                    // Reference not yet resolved, defer to next pass
                    stillUnresolved.Add(deferred);
                }
                catch (SemanticJsonException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new SemanticExpressionException(
                        $"Expression evaluation failed: {ex.Message}",
                        deferred.DefinitionPath,
                        ex);
                }
            }

            if (stillUnresolved.Count == unresolvedExpressions.Count)
            {
                // No progress made in this pass - circular dependency
                throw new SemanticExpressionException(
                    $"Circular or unresolved expression dependencies: {string.Join(", ", stillUnresolved.ConvertAll(x => x.OutputPath))}",
                    "expressions");
            }

            unresolvedExpressions = stillUnresolved;
        }

        if (unresolvedExpressions.Count > 0)
        {
            throw new SemanticExpressionException(
                $"Expression resolution exceeded maximum passes ({maxPasses}). Possible circular dependency.",
                "expressions");
        }
    }

    private DataTable GetSourceTable(DataSet dataSet, string sourceName)
    {
        if (sourceName == "$default")
        {
            if (dataSet.Tables.Count == 0)
            {
                throw new SemanticSourceException(
                    "DataSet contains no tables and default source '$default' was requested.");
            }

            return dataSet.Tables[0];
        }

        if (!dataSet.Tables.Contains(sourceName))
        {
            throw new SemanticSourceException(
                $"DataTable '{sourceName}' was not found in the DataSet. Available tables: {string.Join(", ", GetTableNames(dataSet))}");
        }

        return dataSet.Tables[sourceName]!;
    }

    private static IEnumerable<string> GetTableNames(DataSet dataSet)
    {
        foreach (DataTable table in dataSet.Tables)
        {
            yield return table.TableName;
        }
    }
}
