using System.Collections.Generic;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Configuration for SQL database connections
/// Used for connecting to SQL Server, MySQL, PostgreSQL, etc.
/// </summary>
public class SqlConnectionConfig : IConnectionConfig
{
    /// <summary>
    /// Database server hostname or IP address
    /// Example: "localhost", "db.example.com", "127.0.0.1"
    /// </summary>
    public string Server { get; set; }

    /// <summary>
    /// Database port number
    /// Default ports: SQL Server=1433, MySQL=3306, PostgreSQL=5432
    /// </summary>
    public int Port { get; set; } = 1433;

    /// <summary>
    /// Database name
    /// </summary>
    public string Database { get; set; }

    /// <summary>
    /// Username for database authentication
    /// </summary>
    public string Username { get; set; }

    /// <summary>
    /// Password for database authentication
    /// </summary>
    public string Password { get; set; }

    /// <summary>
    /// Database provider type
    /// Examples: "SqlServer", "MySQL", "PostgreSQL", "Oracle"
    /// </summary>
    public string Provider { get; set; }

    /// <summary>
    /// Whether to use integrated/Windows authentication (SQL Server only)
    /// </summary>
    public bool UseIntegratedSecurity { get; set; }

    /// <summary>
    /// Whether to encrypt the connection
    /// </summary>
    public bool Encrypt { get; set; } = true;

    /// <summary>
    /// Whether to trust the server certificate (useful for development)
    /// </summary>
    public bool TrustServerCertificate { get; set; }

    /// <summary>
    /// Connection timeout in seconds
    /// </summary>
    public int ConnectionTimeout { get; set; } = 30;

    /// <summary>
    /// Validates the SQL connection configuration
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Server))
            errors.Add("Database Server is required");

        if (Port <= 0)
            errors.Add("Database Port must be greater than 0");

        if (string.IsNullOrWhiteSpace(Database))
            errors.Add("Database name is required");

        if (!UseIntegratedSecurity)
        {
            if (string.IsNullOrWhiteSpace(Username))
                errors.Add("Username is required when not using Integrated Security");

            if (string.IsNullOrWhiteSpace(Password))
                errors.Add("Password is required when not using Integrated Security");
        }

        if (string.IsNullOrWhiteSpace(Provider))
            errors.Add("Database Provider is required");

        return errors;
    }
}
