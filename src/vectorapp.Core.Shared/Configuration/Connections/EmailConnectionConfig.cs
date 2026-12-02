using System.Collections.Generic;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Configuration for Email service connections
/// Used for email services like SendGrid, Office 365, AWS SES, etc.
/// </summary>
public class EmailConnectionConfig : IConnectionConfig
{
    /// <summary>
    /// Email service provider type
    /// Examples: "SendGrid", "Office365", "AwsSes", "Mailgun"
    /// </summary>
    public string ServiceProvider { get; set; }

    /// <summary>
    /// API key or authentication token for the email service
    /// </summary>
    public string ApiKey { get; set; }

    /// <summary>
    /// API endpoint/URL for the email service (if applicable)
    /// Example: "https://api.sendgrid.com/v3/mail/send"
    /// </summary>
    public string ApiEndpoint { get; set; }

    /// <summary>
    /// Email address to use as the sender/from address
    /// </summary>
    public string FromEmail { get; set; }

    /// <summary>
    /// Display name for the sender
    /// Example: "My Application"
    /// </summary>
    public string FromName { get; set; }

    /// <summary>
    /// Additional configuration options specific to the service provider
    /// Stored as JSON for flexibility
    /// </summary>
    public string AdditionalSettings { get; set; }

    /// <summary>
    /// Validates the Email service configuration
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(ServiceProvider))
            errors.Add("Service Provider is required");

        if (string.IsNullOrWhiteSpace(ApiKey))
            errors.Add("API Key is required");

        if (string.IsNullOrWhiteSpace(FromEmail))
            errors.Add("From Email is required");

        return errors;
    }
}
