# Twilio Connection Type - Quick Reference Card

## ?? Quick Setup (2 minutes)

```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token-here",
  "fromPhoneNumber": "+14155552671",
  "validatePhoneNumbers": true,
  "maxMessageLength": 1600
}
```

**Where to get credentials**: https://www.twilio.com/console

---

## ?? All Settings

| Setting | Type | Required | Default | Example |
|---------|------|----------|---------|---------|
| `accountSid` | string | ? | - | `ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx` |
| `authToken` | string | ? | - | `your-32-char-token` |
| `fromPhoneNumber` | string | ??* | - | `+14155552671` |
| `messagingServiceSid` | string | ??* | - | `MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx` |
| `defaultCountryCode` | string | ? | - | `US` |
| `validatePhoneNumbers` | bool | ? | true | `true` |
| `maxMessageLength` | int | ? | 1600 | `1600` |
| `useUnicodeEncoding` | bool | ? | false | `false` |
| `enableDeliveryCallbacks` | bool | ? | false | `true` |
| `deliveryCallbackUrl` | string | ??** | - | `https://yourdomain.com/api/callback` |
| `subaccountSid` | string | ? | - | `ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx` |
| `apiEndpointUrl` | string | ? | https://api.twilio.com | `https://api.twilio.com` |
| `requestTimeout` | int | ? | 30 | `30` |
| `maxRetryAttempts` | int | ? | 3 | `3` |
| `enableDetailedLogging` | bool | ? | false | `false` |

**Notes:**
- ??* One of `fromPhoneNumber` or `messagingServiceSid` required
- ??** Required if `enableDeliveryCallbacks` is true

---

## ?? Common Scenarios

### Scenario 1: Single-Number SMS (Simplest)
```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "fromPhoneNumber": "+14155552671"
}
```

### Scenario 2: High-Volume with Delivery Tracking
```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "messagingServiceSid": "MGxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "enableDeliveryCallbacks": true,
  "deliveryCallbackUrl": "https://yourdomain.com/api/twilio/delivery"
}
```

### Scenario 3: International Messages
```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "fromPhoneNumber": "+14155552671",
  "defaultCountryCode": "US"
}
```

### Scenario 4: Messages with Emoji
```json
{
  "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "authToken": "your-auth-token",
  "fromPhoneNumber": "+14155552671",
  "useUnicodeEncoding": true
}
```

---

## ?? Phone Number Formats

**E.164 Format (Required):**
| Country | Format | Example |
|---------|--------|---------|
| USA | +1 + 10 digits | `+14155552671` |
| Canada | +1 + 10 digits | `+14165552671` |
| UK | +44 + digits | `+442071234567` |
| Germany | +49 + digits | `+493012345678` |
| France | +33 + digits | `+33123456789` |
| Japan | +81 + digits | `+81312345678` |
| Australia | +61 + digits | `+61212345678` |

---

## ? Validation Checklist

Before deploying:

- [ ] Account SID starts with "AC"
- [ ] Auth Token is 32+ characters
- [ ] Phone number in E.164 format (+1234567890)
- [ ] Phone number verified in Twilio Console
- [ ] Delivery callback URL is HTTPS (if enabled)
- [ ] Delivery callback URL is publicly accessible (if enabled)
- [ ] Credentials are encrypted in database

---

## ?? Usage Code Snippet

```csharp
// Get configuration
var connection = await _connectionRepository.FirstOrDefaultAsync(connectionId);
var twilioConfig = connection.GetParsedConfiguration() as TwilioConnectionConfig;

// Validate
var errors = twilioConfig.Validate();
if (errors.Count > 0) throw new Exception(string.Join(", ", errors));

// Send SMS
using Twilio;
TwilioClient.Init(twilioConfig.AccountSid, twilioConfig.AuthToken);

var message = await MessageResource.CreateAsync(
    to: "+12025551234",
    from: twilioConfig.FromPhoneNumber,
    body: "Hello from Twilio!"
);

Console.WriteLine($"Sent: {message.Sid}");
```

---

## ?? Security Checklist

- [ ] Never commit credentials to source control
- [ ] Use environment variables for sensitive values
- [ ] Enable delivery callbacks for important messages
- [ ] Regenerate Auth Token if compromised
- [ ] Use HTTPS for all callback URLs
- [ ] Validate recipient phone numbers
- [ ] Monitor usage in Twilio Console
- [ ] Set up rate limiting alerts

---

## ?? Message Segmentation Reference

| Encoding | Chars/SMS | Concatenated SMS |
|----------|-----------|------------------|
| Standard ASCII | 160 | 153 (per message) |
| Unicode/Emoji | 70 | 67 (per message) |

**Billing**: Each SMS segment = 1 charge (even if concatenated)

---

## ?? Regional Endpoints

| Region | Endpoint |
|--------|----------|
| Global | `https://api.twilio.com` |
| Europe | `https://api.dublin.twilio.com` |
| Asia-Pacific | `https://api.sydney.twilio.com` |

---

## ?? Quick Links

- Console: https://www.twilio.com/console
- Documentation: https://www.twilio.com/docs/sms
- Pricing: https://www.twilio.com/sms/pricing
- Status: https://status.twilio.com

---

## ? Troubleshooting

| Error | Fix |
|-------|-----|
| "Invalid Account SID" | Check at console.twilio.com |
| "Invalid phone format" | Use E.164 format: `+1234567890` |
| "Phone not verified" | Verify number in Twilio Console |
| "Rate limit exceeded" | Reduce send rate or use Messaging Service |
| "401 Unauthorized" | Check Account SID and Auth Token |

---

## ?? Monitoring

Check Twilio Console for:
- Message delivery rates
- SMS usage and costs
- Error logs and reasons
- Webhook callback status
- Account alerts and limits

Visit: https://www.twilio.com/console/sms/dashboard
