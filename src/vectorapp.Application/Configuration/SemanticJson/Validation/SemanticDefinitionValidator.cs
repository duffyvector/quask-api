using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using vectorapp.Configuration.SemanticJson.Definitions;
using vectorapp.Configuration.SemanticJson.Exceptions;

namespace vectorapp.Configuration.SemanticJson.Validation;

/// <summary>
/// Validates semantic definitions before transformation.
/// Detects configuration errors early with descriptive error messages.
/// </summary>
public sealed class SemanticDefinitionValidator
{
    private readonly DataSet _dataSet;
    private readonly HashSet<string> _validatedPaths = new();
    private readonly List<string> _validationErrors = new();

    public SemanticDefinitionValidator(DataSet dataSet)
    {
        _dataSet = dataSet ?? throw new ArgumentNullException(nameof(dataSet));
    }

    /// <summary>
    /// Validates a semantic definition against the provided DataSet.
    /// Throws SemanticDefinitionException if validation fails.
    /// </summary>
    public void Validate(SemanticDefinition definition)
    {
        if (definition == null)
        {
            throw new SemanticDefinitionException("Definition is null.");
        }

        _validationErrors.Clear();
        _validatedPaths.Clear();

        // Validate output node
        if (definition.Output == null)
        {
            throw new SemanticDefinitionException("Definition 'output' property is required.");
        }

        ValidateNode(definition.Output, "output");

        if (_validationErrors.Count > 0)
        {
            throw new SemanticDefinitionException(
                $"Definition validation failed with {_validationErrors.Count} error(s):\n" +
                string.Join("\n", _validationErrors.Select(e => $"  - {e}")));
        }
    }

    private void ValidateNode(SemanticNodeDefinition node, string path)
    {
        if (node == null)
        {
            AddError(path, "Node definition is null.");
            return;
        }

        string nodeType = node.Type?.ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(nodeType))
        {
            AddError(path, "Node 'type' property is required.");
            return;
        }

        switch (nodeType)
        {
            case "object":
                ValidateObjectNode(node, path);
                break;

            case "array":
                ValidateArrayNode(node, path);
                break;

            case "value":
                ValidateValueNode(node, path);
                break;

            case "aggregate":
                ValidateAggregateNode(node, path);
                break;

            case "expression":
                ValidateExpressionNode(node, path);
                break;

            default:
                AddError(path, $"Unknown node type '{node.Type}'.");
                break;
        }
    }

    private void ValidateObjectNode(SemanticNodeDefinition node, string path)
    {
        if (node.Properties == null || node.Properties.Count == 0)
        {
            AddError(path, "Object node requires 'properties' dictionary with at least one property.");
            return;
        }

        var propertyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var kvp in node.Properties)
        {
            if (string.IsNullOrWhiteSpace(kvp.Key))
            {
                AddError(path, "Object property name cannot be empty.");
                continue;
            }

            if (!propertyNames.Add(kvp.Key))
            {
                AddError(path, $"Duplicate property name '{kvp.Key}'.");
                continue;
            }

            string propPath = $"{path}.properties.{kvp.Key}";
            ValidateNode(kvp.Value, propPath);
        }
    }

    private void ValidateArrayNode(SemanticNodeDefinition node, string path)
    {
        if (node.Item == null)
        {
            AddError(path, "Array node requires 'item' definition.");
            return;
        }

        string sourceName = node.Source ?? "$default";

        // Validate source table exists
        if (!TableExists(sourceName))
        {
            var availableTables = string.Join(", ", GetTableNames());
            AddError(path,
                $"DataTable '{sourceName}' was not found in the DataSet. Available tables: {availableTables}");
            return;
        }

        string itemPath = $"{path}.item";
        ValidateNode(node.Item, itemPath);
    }

    private void ValidateValueNode(SemanticNodeDefinition node, string path)
    {
        // A value node must have either 'source' or 'value', but not both
        bool hasSource = !string.IsNullOrWhiteSpace(node.Source);
        bool hasValue = node.Value != null;

        if (!hasSource && !hasValue)
        {
            AddError(path, "Value node requires either 'source' (column name) or 'value' (literal).");
            return;
        }

        // If it has a source, we can't validate the column here (context is needed)
        // Column validation happens at transformation time
        // This is OK because array items need a current DataRow context
    }

    private void ValidateAggregateNode(SemanticNodeDefinition node, string path)
    {
        if (string.IsNullOrWhiteSpace(node.From))
        {
            AddError(path, "Aggregate node requires 'from' property (array path).");
            return;
        }

        if (string.IsNullOrWhiteSpace(node.Function))
        {
            AddError(path, "Aggregate node requires 'function' property.");
            return;
        }

        // Validate function
        var validFunctions = new[] { "sum", "count", "average", "avg", "min", "max", "first", "last", "countdistinct" };
        if (!validFunctions.Contains(node.Function.ToLowerInvariant()))
        {
            AddError(path,
                $"Unknown aggregate function '{node.Function}'. " +
                $"Valid functions: {string.Join(", ", validFunctions)}");
        }

        // Validate filter if present
        if (node.Where != null)
        {
            ValidateFilter(node.Where, path);
        }
    }

    private void ValidateExpressionNode(SemanticNodeDefinition node, string path)
    {
        if (string.IsNullOrWhiteSpace(node.Operator))
        {
            AddError(path, "Expression node requires 'operator' property.");
            return;
        }

        var validOperators = new[]
        {
            "add", "subtract", "multiply", "divide",
            "percentchange", "coalesce"
        };

        if (!validOperators.Contains(node.Operator.ToLowerInvariant()))
        {
            AddError(path,
                $"Unknown expression operator '{node.Operator}'. " +
                $"Valid operators: {string.Join(", ", validOperators)}");
        }

        // For operators that need operands, validate them
        if (!node.Operator.Equals("coalesce", StringComparison.OrdinalIgnoreCase))
        {
            if (node.Left == null)
            {
                AddError(path, $"Expression operator '{node.Operator}' requires 'left' operand.");
            }

            if (node.Right == null)
            {
                AddError(path, $"Expression operator '{node.Operator}' requires 'right' operand.");
            }
        }

        // Validate operands
        if (node.Left != null)
        {
            ValidateOperand(node.Left, $"{path}.left");
        }

        if (node.Right != null)
        {
            ValidateOperand(node.Right, $"{path}.right");
        }
    }

    private void ValidateOperand(ExpressionOperand operand, string path)
    {
        if (operand == null)
            return;

        int propertyCount = 0;
        if (!string.IsNullOrWhiteSpace(operand.Ref)) propertyCount++;
        if (operand.Value != null) propertyCount++;
        if (operand.Expression != null) propertyCount++;

        if (propertyCount == 0)
        {
            AddError(path, "Operand must have either 'ref', 'value', or 'expression'.");
            return;
        }

        if (propertyCount > 1)
        {
            AddError(path, "Operand must have only one of 'ref', 'value', or 'expression'.");
            return;
        }

        // If it's a nested expression, validate it
        if (operand.Expression != null)
        {
            ValidateExpressionNode(operand.Expression, path);
        }

        // References are validated at transformation time (they may not exist yet)
    }

    private void ValidateFilter(FilterDefinition filter, string path)
    {
        if (filter == null)
            return;

        if (string.IsNullOrWhiteSpace(filter.Field))
        {
            AddError(path, "Filter requires 'field' property.");
            return;
        }

        if (string.IsNullOrWhiteSpace(filter.Operator))
        {
            AddError(path, "Filter requires 'operator' property.");
            return;
        }

        var validOperators = new[]
        {
            "=", "==", "!=", ">", ">=", "<", "<=",
            "in", "notin", "isnull", "isnotnull"
        };

        if (!validOperators.Contains(filter.Operator, StringComparer.OrdinalIgnoreCase))
        {
            AddError(path,
                $"Unknown filter operator '{filter.Operator}'. " +
                $"Valid operators: {string.Join(", ", validOperators)}");
        }

        // For 'in' and 'notin', value should be an array
        if ((filter.Operator.Equals("in", StringComparison.OrdinalIgnoreCase) ||
             filter.Operator.Equals("notin", StringComparison.OrdinalIgnoreCase)))
        {
            if (filter.Value == null)
            {
                AddError(path, $"Filter operator '{filter.Operator}' requires 'value' array.");
            }
        }
    }

    private bool TableExists(string sourceName)
    {
        if (sourceName == "$default")
        {
            return _dataSet.Tables.Count > 0;
        }

        return _dataSet.Tables.Contains(sourceName);
    }

    private IEnumerable<string> GetTableNames()
    {
        foreach (DataTable table in _dataSet.Tables)
        {
            yield return table.TableName;
        }
    }

    private void AddError(string path, string message)
    {
        _validationErrors.Add($"At {path}: {message}");
    }
}
