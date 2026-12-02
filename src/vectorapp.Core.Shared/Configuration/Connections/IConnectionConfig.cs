using System.Collections.Generic;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Interface for connection configuration objects
/// All connection configurations should implement this interface
/// </summary>
public interface IConnectionConfig
{
    /// <summary>
    /// Validates the configuration and returns a list of validation errors (if any)
    /// </summary>
    /// <returns>A list of validation error messages, or empty list if valid</returns>
    List<string> Validate();
}
