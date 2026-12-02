# Twilio Connection Type - Complete Setup Guide

## Overview

The new **TwilioConnectionConfig** provides complete configuration for sending SMS/text messages via Twilio's API. This guide covers all settings, usage examples, and best practices.

## Quick Start

### 1. Get Your Twilio Credentials

Visit **https://www.twilio.com/console** and collect:
- **Account SID**: Starts with "AC" (e.g., `ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx`)
- **Auth Token**: Your authentication secret
- **Twilio Phone Number**: Your verified Twilio number in E.164 format (e.g., `+14155552671`)

### 2. Create a Twilio Connection

Minimal JSON configuration:

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token-here",
  "fromPhoneNumber": "+14155552671"
}
```

### 3. Send SMS Messages

```csharp
// Get the Twilio connection
var connection = await _connectionRepository.FirstOrDefaultAsync(connectionId);
var twilioConfig = connection.GetParsedConfiguration() as TwilioConnectionConfig;

// Send SMS
var twilioClient = new TwilioRestClient(
    twilioConfig.AccountSid, 
    twilioConfig.AuthToken);

var message = await MessageResource.CreateAsync(
    to: "+1234567890",           // Recipient phone number
    from: twilioConfig.FromPhoneNumber,
    body: "Hello from Twilio!",
    client: twilioClient
);

Console.WriteLine($"SMS sent with SID: {message.Sid}");
```

---

## Configuration Settings Reference

### Required Settings

#### `accountSid` ??
- **Type**: `string`
- **Format**: Must start with "AC"
- **Example**: `ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx`
- **Where to find**: https://www.twilio.com/console
- **Description**: Your Twilio account identifier
- **Security**: Treat as confidential credential

#### `authToken` ??
- **Type**: `string`
- **Minimum length**: 32 characters
- **Example**: `your-32-character-auth-token`
- **Where to find**: https://www.twilio.com/console
- **Description**: Your Twilio API authentication secret
- **Security**: Treat as confidential - regenerate immediately if compromised

#### `fromPhoneNumber` OR `messagingServiceSid`
- **At least one is required**
- See sections below for details

---

### Sender Identification (Choose One)

#### Option A: `fromPhoneNumber` (Most Common)

```json
{
  "fromPhoneNumber": "+14155552671"
}
```

- **Type**: `string`
- **Format**: E.164 format with country code (must start with "+")
- **Valid examples**:
  - `+14155552671` (United States)
  - `+14165552671` (Canada - area code 416)
  - `+442071234567` (United Kingdom)
  - `+33123456789` (France)
  - `+81312345678` (Japan)
- **Where to find**: Twilio Console ? Phone Numbers
- **Validation**: Phone number must be verified in your Twilio account
- **Advantages**:
  - Simple setup
  - Direct control over sender number
  - Good for single sender scenarios

#### Option B: `messagingServiceSid` (Advanced)

```json
{
  "messagingServiceSid": "MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
}
```

- **Type**: `string`
- **Format**: Must start with "MG"
- **Example**: `MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx`
- **Where to find**: Twilio Console ? Messaging Services
- **When to use**:
  - Multiple phone numbers (load balancing)
  - Failover and redundancy
  - Compliance and geographic routing
  - Short code or Alphanumeric Sender ID support
- **Advantages**:
  - High availability
  - Geographic optimization
  - Compliance features
- **Note**: If both are provided, MessagingServiceSid takes precedence

---

### Phone Number Validation

#### `validatePhoneNumbers`

```json
{
  "validatePhoneNumbers": true
}
```

- **Type**: `boolean`
- **Default**: `true`
- **When enabled**: Validates phone number format before sending
- **When disabled**: `false` - skips validation (faster but riskier)
- **Recommended**: `true` (prevents errors from invalid numbers)
- **Validation checks**:
  - E.164 format compliance
  - Country code validity
  - Reasonable phone length

#### `defaultCountryCode`

```json
{
  "defaultCountryCode": "US"
}
```

- **Type**: `string`
- **Format**: 2-letter ISO country code
- **Valid examples**:
  - `US` = United States
  - `CA` = Canada
  - `GB` = United Kingdom
  - `AU` = Australia
  - `NZ` = New Zealand
  - `DE` = Germany
  - `FR` = France
  - `JP` = Japan
  - `CN` = China
- **When used**: Phone numbers without country code are assumed to be from this country
- **Example**: If `defaultCountryCode` is `US` and recipient is `2125551234`, it becomes `+12125551234`
- **Recommended**: Set if you handle numbers without country codes
- **Optional**: If all recipient numbers are in E.164 format, this can be left empty

---

### Message Configuration

#### `maxMessageLength`

```json
{
  "maxMessageLength": 1600
}
```

- **Type**: `integer`
- **Default**: `1600`
- **Standard SMS**: 160 characters per message
- **Unicode SMS**: 70 characters per message
- **Common values**:
  - `160` = Single message only (no concatenation)
  - `320` = Up to 2 concatenated messages
  - `1600` = Up to 10 concatenated messages (recommended)
- **How it works**: Messages longer than `maxMessageLength` are automatically split by Twilio
- **Concatenation**: Twilio adds overhead (~7 characters) when combining messages
- **Billing**: You're charged per SMS segment (each 160/70 char = 1 segment)

#### `useUnicodeEncoding`

```json
{
  "useUnicodeEncoding": false
}
```

- **Type**: `boolean`
- **Default**: `false` (standard ASCII/GSM 7-bit)
- **When true**: Supports Unicode characters and emojis
  - Character limit: 70 per message (vs 160 standard)
  - Example: "Hello ?? World" works
  - Reduces message capacity
- **When false**: Standard ASCII/GSM encoding only
  - Character limit: 160 per message
  - Better compatibility
  - No emoji support
- **Recommendation**:
  - `false` for business notifications
  - `true` for marketing/social messages with emojis

---

### Delivery Tracking

#### `enableDeliveryCallbacks`

```json
{
  "enableDeliveryCallbacks": true,
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/delivery-callback"
}
```

- **Type**: `boolean`
- **Default**: `false`
- **When enabled**: Twilio sends webhook notifications for SMS delivery status
- **Requires**: `deliveryCallbackUrl` to be configured

#### `deliveryCallbackUrl`

```json
{
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/delivery-callback"
}
```

- **Type**: `string`
- **Format**: Must be HTTPS (secure)
- **Required when**: `enableDeliveryCallbacks` is `true`
- **Example**: `https://yourdomain.com/api/webhooks/twilio/delivery`

**Twilio Callback Payload:**

```json
{
  "MessageSid": "SMxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "DeliveryStatus": "delivered",
  "Timestamp": "2024-01-15T10:30:00Z"
}
```

**Possible DeliveryStatus values:**
- `queued` - Message queued for sending
- `sending` - Message being sent to carrier
- `sent` - Message sent to carrier
- `failed` - Message delivery failed
- `delivered` - Message successfully delivered to recipient
- `undelivered` - Message could not be delivered
- `read` - Message read by recipient (WhatsApp only)

---

### Advanced Configuration

#### `messagingServiceSid` (Detailed)

Already covered above, but here's a complete example:

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "messagingServiceSid": "MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/callbacks"
}
```

#### `subaccountSid`

```json
{
  "subaccountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
}
```

- **Type**: `string`
- **Format**: Must start with "AC"
- **When to use**: If your Twilio account uses subaccounts
- **Purpose**: Route messages through a specific subaccount
- **Optional**: Leave empty to use main account
- **Learn more**: https://www.twilio.com/docs/usage/subaccounts

#### `apiEndpointUrl`

```json
{
  "apiEndpointUrl": "https://api.twilio.com"
}
```

- **Type**: `string`
- **Default**: `https://api.twilio.com`
- **When to change**:
  - Using Twilio Edge (regional latency reduction)
  - On-premises/private Twilio deployment
- **Valid endpoints**:
  - `https://api.twilio.com` (default)
  - `https://api.dublin.twilio.com` (Europe)
  - `https://api.sydney.twilio.com` (Asia-Pacific)
  - Custom endpoint for private deployments

---

### Performance & Reliability

#### `requestTimeout`

```json
{
  "requestTimeout": 30
}
```

- **Type**: `integer` (seconds)
- **Default**: `30` seconds
- **Recommended range**: 15-60 seconds
- **When to increase**:
  - High-latency networks
  - Bulk sending with many recipients
- **When to decrease**:
  - Low-latency networks
  - Need fast failure detection

#### `maxRetryAttempts`

```json
{
  "maxRetryAttempts": 3
}
```

- **Type**: `integer`
- **Default**: `3`
- **Valid range**: 0-10
- **What triggers retries**:
  - Temporary network errors
  - API rate limiting (429 errors)
  - Transient server errors (5xx)
- **What does NOT retry**:
  - Authentication errors (401, 403)
  - Invalid phone numbers
  - Permanently failed messages

---

### Debugging & Logging

#### `enableDetailedLogging`

```json
{
  "enableDetailedLogging": true
}
```

- **Type**: `boolean`
- **Default**: `false`
- **When enabled**: Logs detailed request/response for debugging
- **Warning**: Generates verbose logs, disable in production
- **Use for**:
  - Troubleshooting connection issues
  - Debugging API responses
  - Understanding rate limiting

---

## Complete Configuration Examples

### Example 1: Basic SMS Sending (Recommended for Most Users)

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-32-character-auth-token",
  "fromPhoneNumber": "+14155552671",
  "validatePhoneNumbers": true,
  "maxMessageLength": 1600,
  "useUnicodeEncoding": false
}
```

### Example 2: High-Volume Business Messaging

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "messagingServiceSid": "MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "validatePhoneNumbers": true,
  "maxMessageLength": 1600,
  "enableDeliveryCallbacks": true,
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/delivery",
  "requestTimeout": 60,
  "maxRetryAttempts": 5
}
```

### Example 3: Global SMS Service with Regional Routing

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "messagingServiceSid": "MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "defaultCountryCode": "US",
  "validatePhoneNumbers": true,
  "maxMessageLength": 1600,
  "enableDeliveryCallbacks": true,
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/callbacks",
  "apiEndpointUrl": "https://api.twilio.com",
  "requestTimeout": 45,
  "maxRetryAttempts": 3
}
```

### Example 4: Marketing Messages with Emoji Support

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "fromPhoneNumber": "+14155552671",
  "validatePhoneNumbers": true,
  "maxMessageLength": 1600,
  "useUnicodeEncoding": true,
  "enableDetailedLogging": true
}
```

---

## Implementation Guide

### Using TwilioConnectionConfig in Your Code

#### 1. Retrieve and Parse Configuration

```csharp
var connection = await _connectionRepository.FirstOrDefaultAsync(connectionId);
var twilioConfig = connection.GetParsedConfiguration() as TwilioConnectionConfig;

if (twilioConfig == null)
    throw new UserFriendlyException("Invalid Twilio configuration");

// Validate before using
var errors = twilioConfig.Validate();
if (errors.Count > 0)
    throw new UserFriendlyException($"Configuration errors: {string.Join(", ", errors)}");
```

#### 2. Send SMS Message

```csharp
using Twilio;

// Initialize Twilio client
TwilioClient.Init(twilioConfig.AccountSid, twilioConfig.AuthToken);

// Prepare message
var message = await MessageResource.CreateAsync(
    to: recipientPhoneNumber,
    from: twilioConfig.FromPhoneNumber ?? "Twilio",  // Use FromPhoneNumber if set
    body: smsText,
    statusCallback: twilioConfig.EnableDeliveryCallbacks 
        ? new Uri(twilioConfig.DeliveryCallbackUrl) 
        : null
);

Logger.Info($"SMS sent with SID: {message.Sid}");
```

#### 3. Handle Delivery Callbacks

```csharp
// Webhook endpoint to receive Twilio delivery status
[HttpPost("/api/twilio/delivery-callback")]
public async Task TwilioDeliveryCallback([FromForm] string messageSid, [FromForm] string deliveryStatus)
{
    Logger.Info($"SMS {messageSid} status: {deliveryStatus}");
    
    // Update your database with delivery status
    var sms = await _smsRepository.FirstOrDefaultAsync(s => s.TwilioMessageSid == messageSid);
    if (sms != null)
    {
        sms.DeliveryStatus = deliveryStatus;
        sms.DeliveredAt = DateTime.UtcNow;
        await _smsRepository.UpdateAsync(sms);
    }
}
```

---

## Security Best Practices

### 1. Store Credentials Securely ?
- Configuration is automatically encrypted using `SimpleStringCipher`
- Auth Token is encrypted before database storage
- Never log auth credentials

### 2. Use Environment Variables ??
```csharp
var twilioConfig = new TwilioConnectionConfig
{
    AccountSid = Environment.GetEnvironmentVariable("TWILIO_ACCOUNT_SID"),
    AuthToken = Environment.GetEnvironmentVariable("TWILIO_AUTH_TOKEN"),
    FromPhoneNumber = Environment.GetEnvironmentVariable("TWILIO_PHONE_NUMBER")
};
```

### 3. Regenerate Compromised Auth Token ??
If your Auth Token is exposed:
1. Go to https://www.twilio.com/console
2. Click "Auth Token" to regenerate
3. Update your application immediately

### 4. Use Messaging Services for Production ??
- Adds security boundaries
- Enables audit logging
- Supports compliance requirements

### 5. Validate Phone Numbers Before Sending ??
```json
{
  "validatePhoneNumbers": true
}
```

### 6. Use HTTPS for Callbacks ??
```json
{
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/callbacks"
}
```

---

## Validation Reference

The Twilio configuration includes comprehensive validation:

```csharp
var config = new TwilioConnectionConfig { /* ... */ };
var errors = config.Validate();

// Possible validation errors:
// - "Twilio Account SID is required"
// - "Invalid Account SID format. Account SID should start with 'AC'"
// - "Twilio Auth Token is required"
// - "Auth Token appears to be invalid (too short)"
// - "Either FromPhoneNumber or MessagingServiceSid is required"
// - "FromPhoneNumber should start with '+' (E.164 format)"
// - "FromPhoneNumber appears to be invalid (too short)"
// - "Invalid Messaging Service SID format. Should start with 'MG'"
// - "DefaultCountryCode must be a 2-letter ISO country code"
// - "DeliveryCallbackUrl must be HTTPS (secure)"
```

---

## Troubleshooting

| Error | Cause | Solution |
|-------|-------|----------|
| "Account SID is required" | Missing `accountSid` | Get from https://www.twilio.com/console |
| "Auth Token is required" | Missing `authToken` | Get from https://www.twilio.com/console |
| "InvalidAccount error" | Wrong Account SID or Auth Token | Verify credentials at console.twilio.com |
| "Message body is required" | Empty message text | Ensure SMS content is not empty |
| "Invalid `To` phone format" | Phone number not in E.164 format | Use format: +1234567890 |
| "The phone number could not be reached" | Number not SMS-capable | Verify recipient number accepts SMS |
| "Too many requests" | Rate limiting (429 error) | Reduce sending rate or use MessagingServiceSid |

---

## Limits & Quotas

- **Message length**: Up to 1600 characters (auto-segmented)
- **Rate limit**: Depends on account type and Messaging Service configuration
- **Concurrent connections**: Up to 100 (usually)
- **Callback timeout**: Twilio expects response within 15 seconds

---

## Related Resources

- **Twilio Console**: https://www.twilio.com/console
- **Twilio SMS API Docs**: https://www.twilio.com/docs/sms/send-messages
- **Messaging Services**: https://www.twilio.com/docs/messaging/services
- **Delivery Callbacks**: https://www.twilio.com/docs/sms/webhooks/webhook-properties
- **E.164 Phone Numbers**: https://en.wikipedia.org/wiki/E.164
- **ISO Country Codes**: https://en.wikipedia.org/wiki/ISO_3166-1_alpha-2

---

## Next Steps

1. ? Create Twilio account at https://www.twilio.com
2. ? Get Account SID, Auth Token, and Phone Number
3. ? Create Connection in your app with TwilioConnectionConfig
4. ? Test sending SMS via your application
5. ? Set up delivery callbacks for tracking (optional but recommended)
6. ? Implement error handling and logging
7. ? Monitor usage in Twilio Console
