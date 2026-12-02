using System;
using System.Collections.Generic;
using System.Text.Json;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Factory for creating and deserializing connection configuration objects
/// Converts JSON strings to the appropriate IConnectionConfig implementation based on ConnectionType
/// </summary>
public class ConnectionConfigurationFactory
{
    /// <summary>
    /// Deserializes a JSON string to the appropriate IConnectionConfig implementation
    /// based on the provided connection type
    /// </summary>
    /// <param name="jsonConfiguration">JSON string containing the configuration</param>
    /// <param name="connectionType">The type of connection (Smtp, Email, Sql, FTP, or AzureBlobStorage)</param>
    /// <returns>An IConnectionConfig implementation, or null if deserialization fails</returns>
    public static IConnectionConfig CreateFromJson(string jsonConfiguration, string connectionType)
    {
        if (string.IsNullOrWhiteSpace(jsonConfiguration))
            return null;

        try
        {
            return connectionType?.ToLower() switch
            {
                "smtp" => JsonSerializer.Deserialize<SmtpConnectionConfig>(jsonConfiguration, GetJsonOptions()),
                "email" => JsonSerializer.Deserialize<EmailConnectionConfig>(jsonConfiguration, GetJsonOptions()),
                "sql" => JsonSerializer.Deserialize<SqlConnectionConfig>(jsonConfiguration, GetJsonOptions()),
                "ftp" => JsonSerializer.Deserialize<FTPConnectionConfig>(jsonConfiguration, GetJsonOptions()),
                "azureblobstorage" => JsonSerializer.Deserialize<AzureBlobStorageConnectionConfig>(jsonConfiguration, GetJsonOptions()),
                "twilio" => JsonSerializer.Deserialize<TwilioConnectionConfig>(jsonConfiguration, GetJsonOptions()),
                _ => null
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Deserializes a JSON string to the appropriate IConnectionConfig implementation
    /// using the ConnectionType enum
    /// </summary>
    /// <param name="jsonConfiguration">JSON string containing the configuration</param>
    /// <param name="connectionType">The ConnectionType enum value</param>
    /// <returns>An IConnectionConfig implementation, or null if deserialization fails</returns>
    public static IConnectionConfig CreateFromJson(string jsonConfiguration, ConnectionType connectionType)
    {
        return CreateFromJson(jsonConfiguration, connectionType.ToString());
    }

    /// <summary>
    /// Serializes an IConnectionConfig object to a JSON string
    /// </summary>
    /// <param name="config">The configuration object to serialize</param>
    /// <returns>A JSON string representation of the configuration</returns>
    public static string ToJson(IConnectionConfig config)
    {
        if (config == null)
            return null;

        try
        {
            return JsonSerializer.Serialize(config, GetJsonOptions());
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Gets the appropriate configuration type for a given connection type
    /// </summary>
    /// <param name="connectionType">The connection type string</param>
    /// <returns>The Type of the configuration class, or null if not found</returns>
    public static Type GetConfigurationType(string connectionType)
    {
        return connectionType?.ToLower() switch
        {
            "smtp" => typeof(SmtpConnectionConfig),
            "email" => typeof(EmailConnectionConfig),
            "sql" => typeof(SqlConnectionConfig),
            "ftp" => typeof(FTPConnectionConfig),
            "azureblobstorage" => typeof(AzureBlobStorageConnectionConfig),
            "twilio" => typeof(TwilioConnectionConfig),
            _ => null
        };
    }

    /// <summary>
    /// Gets the appropriate configuration type for a given ConnectionType enum
    /// </summary>
    /// <param name="connectionType">The ConnectionType enum value</param>
    /// <returns>The Type of the configuration class</returns>
    public static Type GetConfigurationType(ConnectionType connectionType)
    {
        return GetConfigurationType(connectionType.ToString());
    }

    /// <summary>
    /// Validates if a JSON string is valid for a given connection type
    /// </summary>
    /// <param name="jsonConfiguration">JSON string to validate</param>
    /// <param name="connectionType">The type of connection</param>
    /// <returns>A tuple of (isValid, validationErrors)</returns>
    public static (bool IsValid, List<string> Errors) ValidateConfiguration(string jsonConfiguration, string connectionType)
    {
        var config = CreateFromJson(jsonConfiguration, connectionType);
        if (config == null)
            return (false, new List<string> { "Failed to parse configuration JSON" });

        var errors = config.Validate();
        return (errors.Count == 0, errors);
    }

    /// <summary>
    /// Validates if a JSON string is valid for a given ConnectionType enum
    /// </summary>
    /// <param name="jsonConfiguration">JSON string to validate</param>
    /// <param name="connectionType">The ConnectionType enum value</param>
    /// <returns>A tuple of (isValid, validationErrors)</returns>
    public static (bool IsValid, List<string> Errors) ValidateConfiguration(string jsonConfiguration, ConnectionType connectionType)
    {
        return ValidateConfiguration(jsonConfiguration, connectionType.ToString());
    }

    /// <summary>
    /// Gets the default JsonSerializerOptions for consistent serialization/deserialization
    /// </summary>
    private static JsonSerializerOptions GetJsonOptions()
    {
        return new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
    }
}

