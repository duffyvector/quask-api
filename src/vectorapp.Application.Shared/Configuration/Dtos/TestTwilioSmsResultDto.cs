using System;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// DTO for the result of testing a Twilio SMS connection.
/// Contains information about whether the test SMS was sent successfully and any error messages.
/// </summary>
public class TestTwilioSmsResultDto
{
    /// <summary>
    /// Indicates whether the Twilio SMS test was successful.
    /// True if the test SMS was sent successfully, false otherwise.
    /// </summary>
    public bool IsSuccessful { get; set; }

    /// <summary>
    /// The Twilio Message SID (unique identifier) if the test SMS was sent.
    /// This is useful for tracking the message status later.
    /// Null if the test was unsuccessful.
    /// Format: "SM" followed by 32 hexadecimal characters
    /// Example: "SMxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
    /// </summary>
    public string MessageSid { get; set; }

    /// <summary>
    /// The status of the test message (if sent successfully).
    /// Possible values: queued, sending, sent, failed, delivered, undelivered, read
    /// Typical value for newly sent message: "queued" or "sending"
    /// </summary>
    public string Status { get; set; }

    /// <summary>
    /// Error message if the test was unsuccessful.
    /// Null or empty if the test was successful.
    /// Contains details about what went wrong (e.g., invalid credentials, bad phone number, etc.)
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Creates a new instance of TestTwilioSmsResultDto indicating a successful test.
    /// </summary>
    public static TestTwilioSmsResultDto Success(string messageSid, string status) => new TestTwilioSmsResultDto
    {
        IsSuccessful = true,
        MessageSid = messageSid,
        Status = status,
        ErrorMessage = null
    };

    /// <summary>
    /// Creates a new instance of TestTwilioSmsResultDto indicating a failed test.
    /// </summary>
    public static TestTwilioSmsResultDto Failure(string errorMessage) =>
        new TestTwilioSmsResultDto
        {
            IsSuccessful = false,
            MessageSid = null,
            Status = null,
            ErrorMessage = errorMessage
        };
}
