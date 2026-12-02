using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Configuration for SMTP server connections
/// Used for sending emails via SMTP protocol
/// </summary>
public class SmtpConnectionConfig : IConnectionConfig
{
    /// <summary>
    /// SMTP server hostname or IP address
    /// Example: "smtp.gmail.com", "smtp.office365.com"
    /// </summary>
    [JsonPropertyName("host")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Host { get; set; }

    /// <summary>
    /// SMTP server port number
    /// Common ports: 25 (unencrypted), 587 (TLS), 465 (SSL)
    /// </summary>
    [JsonPropertyName("port")]
    public int Port { get; set; }

    /// <summary>
    /// Username for SMTP authentication
    /// Usually an email address
    /// </summary>
    [JsonPropertyName("username")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Username { get; set; }

    /// <summary>
    /// Password for SMTP authentication
    /// </summary>
    [JsonPropertyName("password")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Password { get; set; }

    /// <summary>
    /// Email address to use as the sender/from address
    /// Accepts both "fromEmail" and "defaultFromAddress" for backward compatibility
    /// </summary>
    [JsonPropertyName("fromEmail")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string FromEmail { get; set; }

    /// <summary>
    /// Display name for the sender
    /// Example: "My Application"
    /// Accepts both "fromName" and "defaultFromDisplayName" for backward compatibility
    /// </summary>
    [JsonPropertyName("fromName")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string FromName { get; set; }

    /// <summary>
    /// Whether to use TLS (Transport Layer Security) for the connection
    /// </summary>
    [JsonPropertyName("useTls")]
    public bool UseTls { get; set; }

    /// <summary>
    /// Whether to use SSL for the connection
    /// </summary>
    [JsonPropertyName("useSsl")]
    public bool UseSsl { get; set; }

    /// <summary>
    /// Whether to validate the SSL certificate (set to false for self-signed certificates)
    /// </summary>
    [JsonPropertyName("validateSslCertificate")]
    public bool ValidateSslCertificate { get; set; } = true;

    // Legacy property names for backward compatibility with old JSON format
    // These map to the new property names during deserialization

    /// <summary>
    /// Legacy: Default from address (maps to FromEmail)
    /// </summary>
    [JsonPropertyName("defaultFromAddress")]
    public string DefaultFromAddress
    {
        get => FromEmail;
        set => FromEmail = value;
    }

    /// <summary>
    /// Legacy: Default from display name (maps to FromName)
    /// </summary>
    [JsonPropertyName("defaultFromDisplayName")]
    public string DefaultFromDisplayName
    {
        get => FromName;
        set => FromName = value;
    }

    /// <summary>
    /// Legacy: SMTP host (maps to Host)
    /// </summary>
    [JsonPropertyName("smtpHost")]
    public string SmtpHost
    {
        get => Host;
        set => Host = value;
    }

    /// <summary>
    /// Legacy: SMTP port (maps to Port)
    /// </summary>
    [JsonPropertyName("smtpPort")]
    public int SmtpPort
    {
        get => Port;
        set => Port = value;
    }

    /// <summary>
    /// Legacy: SMTP username (maps to Username)
    /// </summary>
    [JsonPropertyName("smtpUserName")]
    public string SmtpUserName
    {
        get => Username;
        set => Username = value;
    }

    /// <summary>
    /// Legacy: SMTP password (maps to Password)
    /// </summary>
    [JsonPropertyName("smtpPassword")]
    public string SmtpPassword
    {
        get => Password;
        set => Password = value;
    }

    /// <summary>
    /// Legacy: SMTP domain (not used in current implementation, stored for compatibility)
    /// </summary>
    [JsonPropertyName("smtpDomain")]
    public string SmtpDomain { get; set; }

    /// <summary>
    /// Legacy: SMTP enable SSL (maps to UseSsl)
    /// </summary>
    [JsonPropertyName("smtpEnableSsl")]
    public bool SmtpEnableSsl
    {
        get => UseSsl;
        set => UseSsl = value;
    }

    /// <summary>
    /// Legacy: SMTP use authentication (stored for compatibility, not used in current implementation)
    /// </summary>
    [JsonPropertyName("smtpUseAuthentication")]
    public bool SmtpUseAuthentication { get; set; }

    /// <summary>
    /// Validates the SMTP configuration
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Host))
            errors.Add("SMTP Host is required");

        if (Port <= 0)
            errors.Add("SMTP Port must be greater than 0");

        if (string.IsNullOrWhiteSpace(Username))
            errors.Add("SMTP Username is required");

        if (string.IsNullOrWhiteSpace(Password))
            errors.Add("SMTP Password is required");

        if (string.IsNullOrWhiteSpace(FromEmail))
            errors.Add("From Email is required");

        return errors;
    }
}

