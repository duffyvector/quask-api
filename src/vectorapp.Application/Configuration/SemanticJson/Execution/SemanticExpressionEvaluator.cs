using System;
using System.Text.Json.Nodes;
using vectorapp.Configuration.SemanticJson.Definitions;
using vectorapp.Configuration.SemanticJson.Exceptions;
using vectorapp.Configuration.SemanticJson.Helpers;

namespace vectorapp.Configuration.SemanticJson.Execution;

/// <summary>
/// Evaluates expression nodes with arithmetic and logical operators.
/// </summary>
public interface ISemanticExpressionEvaluator
{
    JsonNode? Evaluate(JsonObject root, SemanticNodeDefinition definition, string definitionPath);
}

/// <summary>
/// Default implementation of expression evaluator.
/// </summary>
public sealed class SemanticExpressionEvaluator : ISemanticExpressionEvaluator
{
    public JsonNode? Evaluate(JsonObject root, SemanticNodeDefinition definition, string definitionPath)
    {
        decimal? left = ResolveOperand(root, definition.Left, definitionPath);
        decimal? right = ResolveOperand(root, definition.Right, definitionPath);

        return definition.Operator?.ToLowerInvariant() switch
        {
            "add" => JsonValue.Create((left ?? 0) + (right ?? 0)),
            "subtract" => JsonValue.Create((left ?? 0) - (right ?? 0)),
            "multiply" => JsonValue.Create((left ?? 0) * (right ?? 0)),
            "divide" => EvaluateDivide(left, right, definition, definitionPath),
            "percentchange" => EvaluatePercentChange(left, right, definition, definitionPath),
            "coalesce" => ResolveOperandAsNode(root, definition.Left, definitionPath) ??
                         ResolveOperandAsNode(root, definition.Right, definitionPath),
            _ => throw new SemanticExpressionException(
                $"Unknown expression operator '{definition.Operator}'.",
                definitionPath)
        };
    }

    private decimal? ResolveOperand(JsonObject root, ExpressionOperand? operand, string definitionPath)
    {
        if (operand == null)
            return null;

        return NumericConverter.ToDecimal(ResolveOperandAsNode(root, operand, definitionPath));
    }

    private JsonNode? ResolveOperandAsNode(JsonObject root, ExpressionOperand? operand, string definitionPath)
    {
        if (operand == null)
            return null;

        // If it's a reference, resolve it
        if (!string.IsNullOrWhiteSpace(operand.Ref))
        {
            var resolved = JsonPathHelper.GetNodeByPath(root, operand.Ref);
            if (resolved == null)
            {
                throw new SemanticReferenceException(
                    $"Reference '{operand.Ref}' could not be resolved.",
                    definitionPath);
            }
            return resolved;
        }

        // If it's a literal value, return it
        if (operand.Value != null)
        {
            return operand.Value;
        }

        // If it's a nested expression, evaluate it
        if (operand.Expression != null)
        {
            return Evaluate(root, operand.Expression, definitionPath);
        }

        return null;
    }

    private JsonNode? EvaluateDivide(decimal? left, decimal? right, SemanticNodeDefinition definition, string definitionPath)
    {
        if (!right.HasValue || right.Value == 0)
        {
            return definition.ZeroDivision?.DeepClone();
        }

        if (!left.HasValue)
        {
            return null;
        }

        return JsonValue.Create(left.Value / right.Value);
    }

    private JsonNode? EvaluatePercentChange(decimal? current, decimal? previous, SemanticNodeDefinition definition, string definitionPath)
    {
        if (!previous.HasValue || previous.Value == 0)
        {
            return definition.ZeroDivision?.DeepClone();
        }

        if (!current.HasValue)
        {
            return null;
        }

        return JsonValue.Create(((current.Value - previous.Value) / previous.Value) * 100m);
    }
}
