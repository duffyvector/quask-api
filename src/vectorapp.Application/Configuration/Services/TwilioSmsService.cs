// Example: TwilioSmsService - Complete Implementation
// This demonstrates how to use the TwilioConnectionConfig in your application

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using Castle.Core.Logging;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using vectorapp.Configuration;
using vectorapp.Configuration.Connections;

namespace vectorapp.Application.Configuration.Services;

/// <summary>
/// Service for sending SMS messages via Twilio
/// Handles configuration retrieval, validation, and message sending
/// </summary>
public interface ITwilioSmsService
{
    /// <summary>
    /// Sends an SMS message to a recipient
    /// </summary>
    /// <param name="connectionId">The Twilio connection ID</param>
    /// <param name="recipientPhoneNumber">Recipient phone in E.164 format</param>
    /// <param name="messageBody">The SMS message text</param>
    /// <returns>Twilio Message SID (unique identifier)</returns>
    Task<string> SendSmsAsync(Guid connectionId, string recipientPhoneNumber, string messageBody);

    /// <summary>
    /// Sends SMS to multiple recipients
    /// </summary>
    Task<Dictionary<string, string>> SendSmsToMultipleAsync(
        Guid connectionId,
        List<string> recipientPhoneNumbers,
        string messageBody);
}

public class TwilioSmsService : ITwilioSmsService, ITransientDependency
{
    private readonly IRepository<Connection, Guid> _connectionRepository;
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public TwilioSmsService(IRepository<Connection, Guid> connectionRepository)
    {
        _connectionRepository = connectionRepository;
    }

    /// <summary>
    /// Sends a single SMS message
    /// </summary>
    public async Task<string> SendSmsAsync(
        Guid connectionId,
        string recipientPhoneNumber,
        string messageBody)
    {
        try
        {
            // Step 1: Retrieve and validate connection
            var connection = await _connectionRepository.FirstOrDefaultAsync(connectionId);
            if (connection == null)
            {
                throw new UserFriendlyException($"Twilio connection not found: {connectionId}");
            }

            // Step 2: Parse Twilio configuration
            var twilioConfig = connection.GetParsedConfiguration() as TwilioConnectionConfig;
            if (twilioConfig == null)
            {
                throw new UserFriendlyException(
                    $"Invalid or missing Twilio configuration for connection: {connection.Name}");
            }

            // Step 3: Validate configuration
            var validationErrors = twilioConfig.Validate();
            if (validationErrors.Count > 0)
            {
                var errorMessage = $"Twilio configuration invalid: {string.Join("; ", validationErrors)}";
                Logger.Error(errorMessage);
                throw new UserFriendlyException(errorMessage);
            }

            // Step 4: Validate recipient phone number (if enabled)
            if (twilioConfig.ValidatePhoneNumbers)
            {
                ValidatePhoneNumber(recipientPhoneNumber, twilioConfig.DefaultCountryCode);
            }

            // Step 5: Validate message content
            if (string.IsNullOrWhiteSpace(messageBody))
            {
                throw new UserFriendlyException("SMS message body cannot be empty");
            }

            if (messageBody.Length > twilioConfig.MaxMessageLength)
            {
                throw new UserFriendlyException(
                    $"SMS message exceeds maximum length of {twilioConfig.MaxMessageLength} characters");
            }

            Logger.Info($"Sending SMS to {recipientPhoneNumber} via Twilio");
            Logger.Debug($"Message length: {messageBody.Length} characters");

            // Step 6: Initialize Twilio client
            TwilioClient.Init(twilioConfig.AccountSid, twilioConfig.AuthToken);

            // Step 7: Determine sender phone number
            var fromPhoneNumber = twilioConfig.FromPhoneNumber;
            if (string.IsNullOrWhiteSpace(fromPhoneNumber))
            {
                // If FromPhoneNumber not set, use MessagingServiceSid
                // Note: When using MessagingServiceSid, the From parameter can be the SID
                fromPhoneNumber = twilioConfig.MessagingServiceSid;
            }

            // Step 8: Build status callback URL if delivery tracking enabled
            Uri statusCallback = null;
            if (twilioConfig.EnableDeliveryCallbacks && !string.IsNullOrWhiteSpace(twilioConfig.DeliveryCallbackUrl))
            {
                statusCallback = new Uri(twilioConfig.DeliveryCallbackUrl);
                Logger.Debug($"Delivery callback enabled: {twilioConfig.DeliveryCallbackUrl}");
            }

            // Step 9: Send SMS via Twilio
            var message = await MessageResource.CreateAsync(
                to: new PhoneNumber(recipientPhoneNumber),
                from: new PhoneNumber(fromPhoneNumber),
                body: messageBody,
                statusCallback: statusCallback
            );

            Logger.Info($"? SMS sent successfully");
            Logger.Info($"  Message SID: {message.Sid}");
            Logger.Info($"  To: {recipientPhoneNumber}");
            Logger.Info($"  From: {fromPhoneNumber}");
            Logger.Info($"  Status: {message.Status}");

            return message.Sid;
        }
        catch (UserFriendlyException)
        {
            throw;  // Re-throw user-friendly exceptions as-is
        }
        catch (Twilio.Exceptions.TwilioException ex)
        {
            Logger.Error($"Twilio API error: {ex.Message}", ex);
            throw new UserFriendlyException(
                $"Failed to send SMS: {ex.Message}",
                ex
            );
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error sending SMS: {ex.Message}", ex);
            throw new UserFriendlyException(
                "An unexpected error occurred while sending SMS",
                ex
            );
        }
    }

    /// <summary>
    /// Sends SMS to multiple recipients
    /// Returns a dictionary mapping phone numbers to message SIDs
    /// </summary>
    public async Task<Dictionary<string, string>> SendSmsToMultipleAsync(
        Guid connectionId,
        List<string> recipientPhoneNumbers,
        string messageBody)
    {
        if (recipientPhoneNumbers == null || recipientPhoneNumbers.Count == 0)
        {
            throw new UserFriendlyException("No recipient phone numbers provided");
        }

        var results = new Dictionary<string, string>();
        var failedRecipients = new List<string>();

        Logger.Info($"Sending SMS to {recipientPhoneNumbers.Count} recipients");

        foreach (var phoneNumber in recipientPhoneNumbers)
        {
            try
            {
                var messageSid = await SendSmsAsync(connectionId, phoneNumber, messageBody);
                results[phoneNumber] = messageSid;
                Logger.Debug($"? SMS to {phoneNumber}: {messageSid}");
            }
            catch (Exception ex)
            {
                Logger.Warn($"? SMS to {phoneNumber} failed: {ex.Message}");
                failedRecipients.Add(phoneNumber);
                results[phoneNumber] = $"ERROR: {ex.Message}";
            }
        }

        Logger.Info($"Bulk SMS complete: {results.Count - failedRecipients.Count}/{recipientPhoneNumbers.Count} sent successfully");

        if (failedRecipients.Count > 0)
        {
            Logger.Warn($"Failed recipients: {string.Join(", ", failedRecipients)}");
        }

        return results;
    }

    /// <summary>
    /// Validates phone number format
    /// Ensures phone number is in E.164 format or can be converted to it
    /// </summary>
    private void ValidatePhoneNumber(string phoneNumber, string defaultCountryCode)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new UserFriendlyException("Phone number cannot be empty");
        }

        var normalizedNumber = phoneNumber.Trim();

        // If number doesn't start with +, try to add country code
        if (!normalizedNumber.StartsWith("+"))
        {
            if (string.IsNullOrWhiteSpace(defaultCountryCode))
            {
                throw new UserFriendlyException(
                    $"Phone number must be in E.164 format (starting with +): {phoneNumber}");
            }

            // Get country code for default country
            var countryCode = GetCountryCode(defaultCountryCode);
            normalizedNumber = $"+{countryCode}{normalizedNumber}";
            Logger.Debug($"Normalized phone number: {phoneNumber} ? {normalizedNumber}");
        }

        // Validate E.164 format
        if (!System.Text.RegularExpressions.Regex.IsMatch(normalizedNumber, @"^\+\d{10,15}$"))
        {
            throw new UserFriendlyException(
                $"Invalid phone number format. Use E.164 format like +12125551234. Provided: {phoneNumber}");
        }
    }

    /// <summary>
    /// Gets country code for ISO 2-letter country code
    /// </summary>
    private string GetCountryCode(string countryCode)
    {
        // Dictionary of country codes - you may want to expand this
        var countryCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "US", "1" },
            { "CA", "1" },
            { "GB", "44" },
            { "AU", "61" },
            { "NZ", "64" },
            { "DE", "49" },
            { "FR", "33" },
            { "JP", "81" },
            { "CN", "86" },
            { "IN", "91" },
            { "BR", "55" },
            { "MX", "52" },
            // Add more as needed
        };

        if (countryCodes.TryGetValue(countryCode, out var code))
        {
            return code;
        }

        throw new UserFriendlyException(
            $"Unknown country code: {countryCode}. Provide phone number in E.164 format.");
    }
}

/// <summary>
/// Example usage in an application service
/// </summary>
public class SmsNotificationAppService
{
    private readonly ITwilioSmsService _twilioSmsService;
    private readonly IRepository<Connection, Guid> _connectionRepository;

    public SmsNotificationAppService(
        ITwilioSmsService twilioSmsService,
        IRepository<Connection, Guid> connectionRepository)
    {
        _twilioSmsService = twilioSmsService;
        _connectionRepository = connectionRepository;
    }

    /// <summary>
    /// Example: Send OTP verification SMS
    /// </summary>
    public async Task SendOtpAsync(string phoneNumber, string otpCode)
    {
        // Get the first Twilio connection (or use a specific one)
        var twilioConnection = await _connectionRepository.FirstOrDefaultAsync(
            c => c.ConnectionType == "Twilio");

        if (twilioConnection == null)
            throw new UserFriendlyException("No Twilio connection configured");

        var message = $"Your verification code is: {otpCode}. Valid for 10 minutes.";

        await _twilioSmsService.SendSmsAsync(
            twilioConnection.Id,
            phoneNumber,
            message
        );
    }

    /// <summary>
    /// Example: Send notification to multiple users
    /// </summary>
    public async Task SendNotificationAsync(List<string> phoneNumbers, string notification)
    {
        var twilioConnection = await _connectionRepository.FirstOrDefaultAsync(
            c => c.ConnectionType == "Twilio");

        if (twilioConnection == null)
            throw new UserFriendlyException("No Twilio connection configured");

        var results = await _twilioSmsService.SendSmsToMultipleAsync(
            twilioConnection.Id,
            phoneNumbers,
            notification
        );

        // Log results, store in database for audit trail, etc.
    }

    /// <summary>
    /// Example: Send SMS with status tracking via webhook
    /// </summary>
    public async Task SendTrackableSmAsync(string phoneNumber, string message)
    {
        var twilioConnection = await _connectionRepository.FirstOrDefaultAsync(
            c => c.ConnectionType == "Twilio");

        var config = twilioConnection.GetParsedConfiguration() as TwilioConnectionConfig;

        // Ensure delivery callbacks are enabled for tracking
        if (!config.EnableDeliveryCallbacks)
            throw new UserFriendlyException("Delivery callbacks must be enabled for SMS tracking");

        var messageSid = await _twilioSmsService.SendSmsAsync(
            twilioConnection.Id,
            phoneNumber,
            message
        );

        // Store messageSid in database to track delivery status later
        // When Twilio calls the delivery callback URL, you'll have the SID to update the record
    }
}
