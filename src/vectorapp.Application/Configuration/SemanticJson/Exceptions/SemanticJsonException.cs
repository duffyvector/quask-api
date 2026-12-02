using System;

namespace vectorapp.Configuration.SemanticJson.Exceptions;

/// <summary>
/// Base exception for semantic JSON transformation errors.
/// Includes definition path information for debugging.
/// </summary>
public class SemanticJsonException : Exception
{
    /// <summary>
    /// Path in the definition where the error occurred (e.g., "output.properties.rows.item").
    /// </summary>
    public string? DefinitionPath { get; }

    public SemanticJsonException(
        string message,
        string? definitionPath = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        DefinitionPath = definitionPath;
    }

    public override string ToString()
    {
        var msg = base.ToString();
        if (!string.IsNullOrEmpty(DefinitionPath))
        {
            msg = $"Definition error at {DefinitionPath}:\n{msg}";
        }
        return msg;
    }
}

/// <summary>
/// Exception for definition validation errors.
/// </summary>
public class SemanticDefinitionException : SemanticJsonException
{
    public SemanticDefinitionException(
        string message,
        string? definitionPath = null,
        Exception? innerException = null)
        : base(message, definitionPath, innerException) { }
}

/// <summary>
/// Exception for source data errors (missing tables, columns, etc.).
/// </summary>
public class SemanticSourceException : SemanticJsonException
{
    public SemanticSourceException(
        string message,
        string? definitionPath = null,
        Exception? innerException = null)
        : base(message, definitionPath, innerException) { }
}

/// <summary>
/// Exception for reference resolution errors.
/// </summary>
public class SemanticReferenceException : SemanticJsonException
{
    public SemanticReferenceException(
        string message,
        string? definitionPath = null,
        Exception? innerException = null)
        : base(message, definitionPath, innerException) { }
}

/// <summary>
/// Exception for expression evaluation errors.
/// </summary>
public class SemanticExpressionException : SemanticJsonException
{
    public SemanticExpressionException(
        string message,
        string? definitionPath = null,
        Exception? innerException = null)
        : base(message, definitionPath, innerException) { }
}

/// <summary>
/// Exception for aggregate calculation errors.
/// </summary>
public class SemanticAggregateException : SemanticJsonException
{
    public SemanticAggregateException(
        string message,
        string? definitionPath = null,
        Exception? innerException = null)
        : base(message, definitionPath, innerException) { }
}
