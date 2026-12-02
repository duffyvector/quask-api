using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Configuration for Twilio connections
/// Used for sending SMS/text messages via Twilio API
/// Get credentials at: https://www.twilio.com/console
/// </summary>
public class TwilioConnectionConfig : IConnectionConfig
{
    /// <summary>
    /// Twilio Account SID (Security Identifier)
    /// Found in Twilio Console at: https://www.twilio.com/console
    /// Format: "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" (starts with AC)
    /// Required for authentication to Twilio API
    /// </summary>
    [JsonPropertyName("accountSid")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string AccountSid { get; set; }

    /// <summary>
    /// Twilio Auth Token
    /// Found in Twilio Console at: https://www.twilio.com/console
    /// Secret credential for API authentication - treat as sensitive as password
    /// If compromised, regenerate immediately in Twilio Console
    /// </summary>
    [JsonPropertyName("authToken")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string AuthToken { get; set; }

    /// <summary>
    /// Twilio Phone Number (sender phone number)
    /// Must be a Twilio phone number verified in your account
    /// Format: "+1XXXXXXXXXX" (E.164 format with country code)
    /// Example: "+14155552671"
    /// This is the number that appears as the sender of SMS messages
    /// </summary>
    [JsonPropertyName("fromPhoneNumber")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string FromPhoneNumber { get; set; }

    /// <summary>
    /// Optional: Messaging Service SID (for more advanced configurations)
    /// If provided, will be used instead of FromPhoneNumber
    /// Format: "MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" (starts with MG)
    /// Allows for failover, load balancing, and other advanced features
    /// Leave empty to use FromPhoneNumber instead
    /// </summary>
    [JsonPropertyName("messagingServiceSid")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string MessagingServiceSid { get; set; }

    /// <summary>
    /// Default country code for phone numbers without country code prefix
    /// Format: Two-letter ISO country code
    /// Example: "US" for United States, "CA" for Canada, "GB" for United Kingdom
    /// Used when recipient phone number doesn't include country code
    /// If not set, recipient must provide full E.164 format number
    /// </summary>
    [JsonPropertyName("defaultCountryCode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string DefaultCountryCode { get; set; }

    /// <summary>
    /// Whether to validate phone numbers before sending
    /// When true, validates phone number format and country code
    /// Helps prevent errors from invalid phone numbers
    /// Default: true
    /// </summary>
    [JsonPropertyName("validatePhoneNumbers")]
    public bool ValidatePhoneNumbers { get; set; } = true;

    /// <summary>
    /// Maximum length for SMS message body
    /// SMS messages longer than this will be split into multiple messages
    /// Standard SMS: 160 characters (160 characters per message)
    /// Unicode SMS: 70 characters (70 characters per message when using Unicode)
    /// Twilio will automatically handle message segmentation
    /// Default: 1600 (allows for up to 10 concatenated messages)
    /// </summary>
    [JsonPropertyName("maxMessageLength")]
    public int MaxMessageLength { get; set; } = 1600;

    /// <summary>
    /// Whether to use Unicode encoding for messages containing special characters
    /// When true, allows emojis and special characters but reduces character limit
    /// When false, uses standard ASCII/GSM 7-bit encoding
    /// Default: false (use standard encoding for better compatibility)
    /// </summary>
    [JsonPropertyName("useUnicodeEncoding")]
    public bool UseUnicodeEncoding { get; set; } = false;

    /// <summary>
    /// Whether to enable delivery status callbacks
    /// When true, Twilio will send webhook callbacks when SMS is delivered/failed
    /// Requires DeliveryCallbackUrl to be configured
    /// Default: false
    /// </summary>
    [JsonPropertyName("enableDeliveryCallbacks")]
    public bool EnableDeliveryCallbacks { get; set; } = false;

    /// <summary>
    /// Webhook URL for SMS delivery status callbacks
    /// Twilio will POST to this URL with delivery status (delivered, failed, sent, etc.)
    /// Only used if EnableDeliveryCallbacks is true
    /// Must be publicly accessible HTTPS URL
    /// Format: "https://yourdomain.com/api/twilio/delivery-callback"
    /// Example payload: { "MessageSid": "...", "DeliveryStatus": "delivered" }
    /// </summary>
    [JsonPropertyName("deliveryCallbackUrl")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string DeliveryCallbackUrl { get; set; }

    /// <summary>
    /// Optional: Twilio Subaccount SID
    /// If your account uses subaccounts, specify which subaccount to use
    /// Format: "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" (starts with AC)
    /// Leave empty to use the main account
    /// </summary>
    [JsonPropertyName("subaccountSid")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string SubaccountSid { get; set; }

    /// <summary>
    /// Custom API endpoint URL (for Twilio Edge or on-premises deployments)
    /// Default: "https://api.twilio.com"
    /// Only change this if you're using Twilio Edge or a private deployment
    /// Leave empty to use standard Twilio API
    /// </summary>
    [JsonPropertyName("apiEndpointUrl")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string ApiEndpointUrl { get; set; }

    /// <summary>
    /// Request timeout in seconds for Twilio API calls
    /// Default: 30 seconds
    /// Increase if dealing with high-latency networks
    /// </summary>
    [JsonPropertyName("requestTimeout")]
    public int RequestTimeout { get; set; } = 30;

    /// <summary>
    /// Maximum number of retry attempts if API call fails
    /// Default: 3
    /// Twilio client will automatically retry on transient errors
    /// </summary>
    [JsonPropertyName("maxRetryAttempts")]
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Whether to log detailed request/response information for debugging
    /// Default: false
    /// Enable only for troubleshooting (logs are verbose)
    /// </summary>
    [JsonPropertyName("enableDetailedLogging")]
    public bool EnableDetailedLogging { get; set; } = false;

    /// <summary>
    /// Validates the Twilio configuration
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Validate required fields
        if (string.IsNullOrWhiteSpace(AccountSid))
            errors.Add("Twilio Account SID is required");
        else if (!AccountSid.StartsWith("AC"))
            errors.Add("Invalid Account SID format. Account SID should start with 'AC'");

        if (string.IsNullOrWhiteSpace(AuthToken))
            errors.Add("Twilio Auth Token is required");
        else if (AuthToken.Length < 32)
            errors.Add("Auth Token appears to be invalid (too short)");

        // At least one sender identification is required
        if (string.IsNullOrWhiteSpace(FromPhoneNumber) && string.IsNullOrWhiteSpace(MessagingServiceSid))
            errors.Add("Either FromPhoneNumber or MessagingServiceSid is required");

        // Validate FromPhoneNumber if provided
        if (!string.IsNullOrWhiteSpace(FromPhoneNumber))
        {
            if (!FromPhoneNumber.StartsWith("+"))
                errors.Add("FromPhoneNumber should start with '+' (E.164 format)");
            if (FromPhoneNumber.Length < 10)
                errors.Add("FromPhoneNumber appears to be invalid (too short)");
        }

        // Validate MessagingServiceSid if provided
        if (!string.IsNullOrWhiteSpace(MessagingServiceSid))
        {
            if (!MessagingServiceSid.StartsWith("MG"))
                errors.Add("Invalid Messaging Service SID format. Should start with 'MG'");
        }

        // Validate optional fields
        if (!string.IsNullOrWhiteSpace(DefaultCountryCode))
        {
            if (DefaultCountryCode.Length != 2)
                errors.Add("DefaultCountryCode must be a 2-letter ISO country code (e.g., 'US', 'CA', 'GB')");
        }

        if (MaxMessageLength <= 0)
            errors.Add("MaxMessageLength must be greater than 0");

        if (RequestTimeout <= 0)
            errors.Add("RequestTimeout must be greater than 0");

        if (MaxRetryAttempts < 0)
            errors.Add("MaxRetryAttempts cannot be negative");

        // Validate delivery callback configuration
        if (EnableDeliveryCallbacks)
        {
            if (string.IsNullOrWhiteSpace(DeliveryCallbackUrl))
                errors.Add("DeliveryCallbackUrl is required when EnableDeliveryCallbacks is true");
            else if (!DeliveryCallbackUrl.StartsWith("https://"))
                errors.Add("DeliveryCallbackUrl must be HTTPS (secure)");
        }

        // Validate subaccount SID if provided
        if (!string.IsNullOrWhiteSpace(SubaccountSid))
        {
            if (!SubaccountSid.StartsWith("AC"))
                errors.Add("Invalid Subaccount SID format. Should start with 'AC'");
        }

        return errors;
    }
}
