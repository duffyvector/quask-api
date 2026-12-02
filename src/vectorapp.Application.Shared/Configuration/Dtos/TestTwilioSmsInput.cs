using System;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Input DTO for testing a Twilio SMS connection.
/// Contains the connection ID and test phone number to send a test message to.
/// </summary>
public class TestTwilioSmsInput
{
    /// <summary>
    /// The ID of the Twilio connection to test
    /// </summary>
    public Guid ConnectionId { get; set; }

    /// <summary>
    /// The phone number to send the test SMS to (E.164 format: +1234567890)
    /// This is the recipient phone number that will receive the test message
    /// </summary>
    public string TestPhoneNumber { get; set; }

    /// <summary>
    /// Optional custom test message to send.
    /// If not provided, a default test message will be used.
    /// </summary>
    public string TestMessage { get; set; }
}
