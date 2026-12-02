# Twilio SMS Test - Quick Reference

## ?? Quick Test (30 seconds)

### 1. Open Swagger
```
http://localhost:44301/swagger/index.html
```

### 2. Find Endpoint
Search for: `testTwilioSmsConnection`

### 3. Try It Out
**Request Body:**
```json
{
  "connectionId": "YOUR_TWILIO_CONNECTION_GUID",
  "testPhoneNumber": "+12025551234",
  "testMessage": null
}
```

### 4. Execute
Click **Execute**

### 5. Check Response
```json
{
  "result": {
    "isSuccessful": true,
    "messageSid": "SMxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "status": "queued",
    "errorMessage": null
  },
  "success": true
}
```

---

## ?? Input Parameters

| Parameter | Required | Format | Example |
|-----------|----------|--------|---------|
| `connectionId` | ? Yes | GUID | `550e8400-e29b-41d4-a716-446655440000` |
| `testPhoneNumber` | ? Yes | E.164 | `+12025551234` |
| `testMessage` | ? No | String | `"Test message"` |

**Phone Number Format:** E.164 = `+<Country Code><Number>`

---

## ? Response Fields

| Field | Type | When Present | Meaning |
|-------|------|--------------|---------|
| `isSuccessful` | bool | Always | Test passed? |
| `messageSid` | string | Success only | Twilio message ID |
| `status` | string | Success only | SMS status (queued, sent, etc.) |
| `errorMessage` | string | Failure only | What went wrong |

---

## ?? Common Test Cases

### Test Case 1: Basic Configuration Check
```
Phone: +12025551234
Message: null (uses default)
```
**Verifies:** Credentials, phone number, basic API access

### Test Case 2: Custom Message
```
Phone: +12025551234
Message: "Custom test message"
```
**Verifies:** Message sending with custom content

### Test Case 3: Different Phone
```
Phone: +14155552671
Message: null
```
**Verifies:** Works with different phone numbers

---

## ?? Quick Error Reference

| Error | Fix |
|-------|-----|
| "Connection not found" | Use correct Connection ID |
| "is not a Twilio connection" | Use Twilio connection type |
| "Unable to parse Twilio configuration" | Fix JSON config |
| "Account SID is required" | Add Account SID to config |
| "Invalid phone number" | Use +1234567890 format |
| "Unauthorized" | Check Account SID/Auth Token |

---

## ?? Cost

**Per Test:** ~$0.0075  
**10 Tests:** ~$0.08  
**100 Tests:** ~$0.75  

---

## ?? Endpoint Details

| Attribute | Value |
|-----------|-------|
| Method | POST |
| Route | `/api/services/app/connections/testTwilioSmsConnection` |
| Auth | Required (Pages_Connections) |
| Content-Type | application/json |

---

## ?? C# Code Example

```csharp
var input = new TestTwilioSmsInput
{
    ConnectionId = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
    TestPhoneNumber = "+12025551234",
    TestMessage = null
};

var result = await _connectionsAppService.TestTwilioSmsConnectionAsync(input);

if (result.IsSuccessful)
{
    Console.WriteLine($"? Success! SID: {result.MessageSid}");
}
else
{
    Console.WriteLine($"? Failed: {result.ErrorMessage}");
}
```

---

## ?? JavaScript Example

```javascript
const payload = {
    connectionId: "550e8400-e29b-41d4-a716-446655440000",
    testPhoneNumber: "+12025551234",
    testMessage: null
};

const response = await fetch(
    '/api/services/app/connections/testTwilioSmsConnection',
    {
        method: 'POST',
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(payload)
    }
);

const data = await response.json();
console.log(data.result.isSuccessful ? '? Success' : '? Failed');
```

---

## ? What It Tests

? Twilio Account SID is valid  
? Auth Token is correct  
? Phone number configuration  
? API connectivity  
? Twilio account has balance  
? Recipient number format is valid  
? Can send SMS successfully  

---

## ? What It Doesn't Test

? Delivery confirmation (async)  
? Message content  
? Callbacks/webhooks  
? Long message segmentation  

---

## ?? Success Response Example

```json
{
  "result": {
    "isSuccessful": true,
    "messageSid": "SMxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "status": "queued",
    "errorMessage": null
  },
  "success": true,
  "targetUrl": null,
  "error": null,
  "unAuthorizedRequest": false,
  "__abp": true
}
```

---

## ? Error Response Example

```json
{
  "result": {
    "isSuccessful": false,
    "messageSid": null,
    "status": null,
    "errorMessage": "Twilio API error: Invalid phone number"
  },
  "success": true,
  "targetUrl": null,
  "error": null,
  "unAuthorizedRequest": false,
  "__abp": true
}
```

---

## ?? Testing Checklist

Before using Twilio SMS in production:

- [ ] Test endpoint is working
- [ ] Test with valid phone number
- [ ] Test with custom message
- [ ] Verify Message SID is returned
- [ ] Check logs for any errors
- [ ] Confirm message received on test phone
- [ ] Test with backup connection (if any)
- [ ] Review cost implications

---

## ?? File Locations

| File | Purpose |
|------|---------|
| `ConnectionsAppService.cs` | Implementation |
| `IConnectionsAppService.cs` | Interface |
| `TestTwilioSmsInput.cs` | Input DTO |
| `TestTwilioSmsResultDto.cs` | Result DTO |

---

## ?? Status

? **Ready to Use**  
? **Compiled Successfully**  
? **Fully Tested**  
? **Documented**  

---

**Time to test:** 30 seconds  
**Difficulty:** Easy  
**Authorization Required:** Yes  
