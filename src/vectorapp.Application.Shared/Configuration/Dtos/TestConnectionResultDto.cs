using System;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// DTO for the result of testing a database connection.
/// Contains information about whether the connection was successful and any error messages.
/// </summary>
public class TestConnectionResultDto
{
    /// <summary>
    /// Indicates whether the connection test was successful.
    /// True if the connection could be opened successfully, false otherwise.
    /// </summary>
    public bool IsConnected { get; set; }

    /// <summary>
    /// Error message if the connection test failed.
    /// Null or empty if the connection was successful.
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Creates a new instance of TestConnectionResultDto indicating a successful connection.
    /// </summary>
    public static TestConnectionResultDto Success() => new TestConnectionResultDto { IsConnected = true };

    /// <summary>
    /// Creates a new instance of TestConnectionResultDto indicating a failed connection.
    /// </summary>
    public static TestConnectionResultDto Failure(string errorMessage) =>
        new TestConnectionResultDto { IsConnected = false, ErrorMessage = errorMessage };
}
