using System;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Represents a string replacement pair used for dynamic query expansion.
/// </summary>
public class StringReplacementDto
{
    /// <summary>
    /// The text to find and replace in user prompts
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The replacement text to substitute
    /// </summary>
    public string Value { get; set; }
}