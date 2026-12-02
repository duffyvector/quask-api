# Text Message System: Quick Start Cheat Sheet

## ?? YOU ARE HERE
Building: **SMS messaging system with Twilio + ESB**

## ?? THE GOAL (In Plain English)
"Users send/receive text messages. System queues them. Background job sends to Twilio. Everything is tracked."

---

## ??? THREE CORE PIECES

### 1?? QUEUE TABLES (Store pending messages)
```
TextMessageOutbox     ?  "Messages to send"
TextMessageInbox      ?  "Messages received"
StatusCallbacks       ?  "Delivery confirmations"
```

### 2?? BACKGROUND JOBS (Process queues)
```
SendQueuedTextMessagesJob     ?  Runs every 30 seconds
ProcessInboundTextMessagesJob ?  Runs every 10 seconds
```

### 3?? WEBHOOK HANDLERS (Receive from Twilio)
```
/api/webhooks/twilio/inbound  ?  Incoming SMS
/api/webhooks/twilio/status   ?  Delivery status
```

---

## ?? BUILD CHECKLIST (In Order)

### WEEK 1: Entities & Foundation
- [ ] Create `TextMessageOutbox` entity
- [ ] Create `TextMessageInbox` entity
- [ ] Create `TextMessageStatusCallback` entity
- [ ] Run migration
- [ ] Create DTOs

### WEEK 2: Logic & Jobs
- [ ] Create `TextMessagesAppService`
- [ ] Create `SendQueuedTextMessagesJob`
- [ ] Create `ProcessInboundTextMessagesJob`
- [ ] Create `TextMessagesController` (API)
- [ ] Create webhook controller

### WEEK 3: ESB (Optional for now)
- [ ] Setup RabbitMQ
- [ ] Create `ITextMessagePublisher`
- [ ] Create consumer service
- [ ] Integrate with jobs

### WEEK 4: Admin & Monitoring
- [ ] Create dashboard
- [ ] Add resend functionality
- [ ] Add metrics/alerts
- [ ] Full testing

---

## ?? KEY CODE PATTERNS

### Pattern 1: Queue a Message
```csharp
// Create outbox record
var outbox = new TextMessageOutbox
{
    PhoneNumber = "+1-555-0123",
    MessageBody = "Hello!",
    Status = "Pending",
    RetryCount = 0,
    MaxRetries = 5,
    NextRetryTime = DateTime.UtcNow  // Send immediately
};
await _outboxRepository.InsertAsync(outbox);
```

### Pattern 2: Process Queue (Background Job)
```csharp
// Get pending
var pending = _outboxRepository
    .GetAll()
    .Where(m => m.Status == "Pending" && m.NextRetryTime <= UtcNow)
    .ToList();

// Send each
foreach (var msg in pending)
{
    try
    {
        msg.Status = "Sending";
        var response = await SendViaAPI(msg);
        msg.Status = "Sent";
        msg.TwilioMessageSid = response.Sid;
    }
    catch (Exception ex)
    {
        // Retry later
        msg.Status = "Pending";
        msg.NextRetryTime = DateTime.UtcNow.AddSeconds(Math.Pow(2, msg.RetryCount));
        msg.ErrorMessage = ex.Message;
    }
    await _repo.UpdateAsync(msg);
}
```

### Pattern 3: Webhook Handler
```csharp
[HttpPost("twilio/inbound")]
public async Task<IActionResult> ReceiveInbound()
{
    // 1. Validate signature
    if (!_validator.IsValid(Request)) return Unauthorized();
    
    // 2. Extract data
    var from = Request.Form["From"];
    var body = Request.Form["Body"];
    var sid = Request.Form["MessageSid"];
    
    // 3. Queue for processing
    var inbox = new TextMessageInbox
    {
        PhoneNumber = from,
        MessageBody = body,
        TwilioMessageSid = sid,
        Status = "Received",
        ProcessingStatus = "Pending"
    };
    await _inboxRepository.InsertAsync(inbox);
    
    // 4. Return 200 immediately
    return Ok();
}
```

---

## ?? ENTITY REFERENCE

### TextMessageOutbox (Sending Queue)
```csharp
Id                   // Guid
PhoneNumber          // "+1-555-0123"
MessageBody          // "Hello!"
Status               // "Pending" | "Sending" | "Sent" | "Failed"
TwilioMessageSid     // "SM123..." (after sent)
RetryCount           // 0, 1, 2, 3, 4, 5
MaxRetries           // 5
NextRetryTime        // When to retry
SentTime             // When actually sent
ErrorMessage         // If failed
ConversationThreadId // Link to thread
CreationTime         // When created
```

### TextMessageInbox (Receiving Queue)
```csharp
Id                   // Guid
PhoneNumber          // "+1-555-0123"
MessageBody          // "Reply message"
Status               // "Received" | "Processed"
TwilioMessageSid     // "SM123..."
ProcessingStatus     // "Pending" | "Processed" | "Failed"
ConversationThreadId // Auto-matched
AssignedContactId    // Auto-matched
CreationTime         // When received
ProcessedTime        // When processed
```

### TextMessageStatusCallback (Tracking)
```csharp
Id                   // Guid
TextMessageOutboxId  // Link to outbox
TwilioMessageSid     // "SM123..."
Status               // "delivered" | "failed"
ErrorCode            // "21610", etc.
CallbackTimestamp    // When Twilio called
ProcessedTime        // When we processed it
```

---

## ?? RETRY LOGIC (Copy-Paste)

```csharp
private void HandleRetry(TextMessageOutbox message, Exception ex)
{
    message.ErrorMessage = ex.Message;
    
    if (message.RetryCount >= message.MaxRetries)
    {
        // Max retries exceeded
        message.Status = "Failed";
        message.NextRetryTime = null;
        Logger.Error($"Message {message.Id} failed after {message.MaxRetries} attempts");
    }
    else
    {
        // Schedule next retry
        // Backoff: 1, 2, 4, 8, 16 seconds
        int secondsDelay = (int)Math.Pow(2, message.RetryCount);
        message.NextRetryTime = DateTime.UtcNow.AddSeconds(secondsDelay);
        message.Status = "Pending";
        Logger.Warn($"Message {message.Id} will retry in {secondsDelay}s");
    }
}
```

---

## ?? SQL QUICK QUERIES

### View pending messages
```sql
SELECT * FROM TextMessageOutbox 
WHERE Status = 'Pending' 
ORDER BY NextRetryTime
```

### View failed messages
```sql
SELECT * FROM TextMessageOutbox 
WHERE Status = 'Failed' 
ORDER BY CreationTime DESC
```

### View sent messages (last 24h)
```sql
SELECT * FROM TextMessageOutbox 
WHERE Status = 'Sent' 
  AND SentTime >= DATEADD(day, -1, GETUTCDATE())
ORDER BY SentTime DESC
```

### View inbound messages
```sql
SELECT * FROM TextMessageInbox 
WHERE ProcessingStatus = 'Processed' 
ORDER BY CreationTime DESC
```

### View delivery confirmations
```sql
SELECT * FROM TextMessageStatusCallbacks 
ORDER BY CallbackTimestamp DESC
```

---

## ?? API ENDPOINTS

### Send SMS
```
POST /api/text-messages/send

{
  "recipientPhoneNumber": "+1-555-0123",
  "messageBody": "Hello!",
  "conversationThreadId": "guid-optional"
}

Response: 200
{
  "id": "guid",
  "phoneNumber": "+1-555-0123",
  "status": "Pending",
  "creationTime": "2026-09-23T10:30:00Z"
}
```

### Check Status
```
GET /api/text-messages/status/{messageId}

Response: 200
{
  "messageId": "guid",
  "phoneNumber": "+1-555-0123",
  "status": "Sent",
  "creationTime": "...",
  "sentTime": "...",
  "deliveredTime": "..."
}
```

### Resend Failed
```
POST /api/text-messages/{messageId}/resend

Response: 200
{
  "success": true,
  "message": "Message queued for resend"
}
```

### Webhook: Inbound SMS
```
POST /api/webhooks/twilio/inbound-sms

(Form data from Twilio)
From=+1-555-0123&Body=Reply&MessageSid=SM123...

Response: 200 OK
```

### Webhook: Delivery Status
```
POST /api/webhooks/twilio/sms-status

(Form data from Twilio)
MessageSid=SM123...&MessageStatus=delivered&ErrorCode=

Response: 200 OK
```

---

## ?? TWILIO SIGNATURE VALIDATION

```csharp
public bool IsValidRequest(HttpRequest request, string url)
{
    var authToken = _config["Twilio:AuthToken"];
    var signature = request.Headers["X-Twilio-Signature"].ToString();
    var validator = new Twilio.Security.RequestValidator(authToken);
    
    var dict = request.Form.ToDictionary(
        x => x.Key,
        x => (object)x.Value.ToString()
    );
    
    return validator.Validate(url, dict);
}
```

---

## ?? HANGFIRE REGISTRATION

```csharp
// In Module or Startup
RecurringJob.AddOrUpdate<SendQueuedTextMessagesJob>(
    "send-queued-text-messages",
    job => job.SendQueuedMessages(),
    Cron.SecondInterval(30)  // Every 30 seconds
);

RecurringJob.AddOrUpdate<ProcessInboundTextMessagesJob>(
    "process-inbound-text-messages",
    job => job.ProcessInboundMessages(),
    Cron.SecondInterval(10)  // Every 10 seconds
);
```

---

## ?? TWILIO CONFIG (appsettings.json)

```json
{
  "Twilio": {
    "AccountSid": "AC...",
    "AuthToken": "your-token",
    "SenderNumber": "+1-555-7890"
  },
  "TextMessaging": {
    "QueueSettings": {
      "SendJobIntervalSeconds": 30,
      "ProcessInboundIntervalSeconds": 10,
      "MaxRetries": 5,
      "RetryBackoffBase": 2
    }
  }
}
```

---

## ?? TESTING CHECKLIST

```
[ ] Send message ? appears in TextMessageOutbox
[ ] Message status = "Pending"
[ ] NextRetryTime is set
[ ] Run job manually
[ ] Message sent to Twilio
[ ] Status updated to "Sent"
[ ] TwilioMessageSid populated

[ ] Receive webhook from Twilio
[ ] Signature validation works
[ ] Message appears in TextMessageInbox
[ ] Run job manually
[ ] Phone matched to Contact
[ ] Message linked to ConversationThread

[ ] Status callback from Twilio
[ ] Status updated in Outbox
[ ] Callback record created
```

---

## ?? COMMON ISSUES & FIXES

### Issue: "Message not sending"
**Check:**
- [ ] `NextRetryTime <= UtcNow` ?
- [ ] `Status = "Pending"` ?
- [ ] Is job running (Hangfire dashboard)?
- [ ] Any errors in database ErrorMessage column?

### Issue: "Webhook not being called"
**Check:**
- [ ] Did you configure webhook URL in Twilio console?
- [ ] Is URL public (not localhost)?
- [ ] Is endpoint decorated with `[AllowAnonymous]`?
- [ ] Check Hangfire logs for errors

### Issue: "Retries not working"
**Check:**
- [ ] Is `NextRetryTime` being updated?
- [ ] Is `RetryCount` incrementing?
- [ ] Is job running frequently enough?
- [ ] Check status = "Failed" vs "Pending"

### Issue: "Phone number not matching"
**Check:**
- [ ] Is phone in E.164 format? "+1-555-0123"
- [ ] Does contact have exact same format?
- [ ] Try manual query: `WHERE PhoneNumber = ...`

---

## ?? MIGRATION SQL

```sql
CREATE TABLE TextMessageOutbox (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId INT,
    PhoneNumber NVARCHAR(20) NOT NULL,
    MessageBody NVARCHAR(MAX) NOT NULL,
    Status NVARCHAR(50) DEFAULT 'Pending',
    TwilioMessageSid NVARCHAR(34),
    RetryCount INT DEFAULT 0,
    MaxRetries INT DEFAULT 5,
    NextRetryTime DATETIME2,
    SentTime DATETIME2,
    ErrorMessage NVARCHAR(1000),
    ConversationThreadId UNIQUEIDENTIFIER,
    CreationTime DATETIME2 NOT NULL,
    CreatorUserId BIGINT,
    LastModificationTime DATETIME2,
    LastModifierUserId BIGINT,
    INDEX IX_Status_NextRetry (Status, NextRetryTime),
    INDEX IX_TwilioSid (TwilioMessageSid)
);

-- Similar for TextMessageInbox and StatusCallbacks
```

---

## ?? DEPLOY CHECKLIST

Before going live:
- [ ] All migrations applied
- [ ] Hangfire jobs registered
- [ ] Twilio credentials configured
- [ ] Webhook URLs updated in Twilio
- [ ] Database backups working
- [ ] Monitoring/alerts set up
- [ ] Error logs configured
- [ ] Load tested
- [ ] Admin dashboard tested
- [ ] Documentation updated

---

## ?? REFERENCE FILES IN YOUR REPO

| Need | Look At |
|------|---------|
| Queue pattern | `SendQueuedEmailsJob.cs` |
| Twilio integration | `TwilioSmsSender.cs` |
| Background jobs | `ExportJobsAppService.cs` |
| Error handling | `UserEmailer.cs` |
| Multi-tenant | `SendQueuedEmailsJob.cs` |

---

## ?? EXAMPLE: Complete Send Flow

```csharp
// 1. USER SENDS MESSAGE
public async Task<TextMessageDto> SendAsync(SendTextMessageDto input)
{
    // Validate
    if (!IsValidPhoneNumber(input.PhoneNumber))
        throw new UserFriendlyException("Invalid phone number");
    
    // Create outbox
    var outbox = new TextMessageOutbox
    {
        PhoneNumber = input.PhoneNumber,
        MessageBody = input.MessageBody,
        Status = "Pending",
        RetryCount = 0,
        MaxRetries = 5,
        NextRetryTime = DateTime.UtcNow,
        ConversationThreadId = input.ConversationThreadId,
        TenantId = AbpSession.TenantId
    };
    
    await _outboxRepository.InsertAsync(outbox);
    
    // Return DTO
    return new TextMessageDto
    {
        Id = outbox.Id,
        PhoneNumber = outbox.PhoneNumber,
        Status = "Pending",
        CreationTime = outbox.CreationTime
    };
}

// 2. BACKGROUND JOB RUNS (30 seconds later)
public async Task SendQueuedMessagesAsync()
{
    var pending = _outboxRepository
        .GetAll()
        .Where(m => m.Status == "Pending" && m.NextRetryTime <= UtcNow)
        .ToList();
    
    foreach (var message in pending)
    {
        try
        {
            // Send to Twilio
            var response = await _twilioSmsSender.SendAsync(
                message.PhoneNumber,
                message.MessageBody
            );
            
            // Update success
            message.Status = "Sent";
            message.TwilioMessageSid = response.Sid;
            message.SentTime = DateTime.UtcNow;
            message.ErrorMessage = null;
            message.NextRetryTime = null;
        }
        catch (Exception ex)
        {
            // Handle failure
            message.ErrorMessage = ex.Message;
            
            if (message.RetryCount >= message.MaxRetries)
            {
                message.Status = "Failed";
                message.NextRetryTime = null;
            }
            else
            {
                message.Status = "Pending";
                message.RetryCount++;
                var delay = Math.Pow(2, message.RetryCount);
                message.NextRetryTime = DateTime.UtcNow.AddSeconds(delay);
            }
        }
        
        await _outboxRepository.UpdateAsync(message);
    }
}

// 3. STATUS CALLBACK (Optional, from Twilio)
public async Task UpdateStatusAsync(string sid, string status)
{
    var outbox = await _outboxRepository
        .FirstOrDefaultAsync(m => m.TwilioMessageSid == sid);
    
    if (outbox != null)
    {
        outbox.Status = status;  // "delivered" or "failed"
        await _outboxRepository.UpdateAsync(outbox);
    }
}
```

---

## ? YOU'RE READY!

Print this sheet. Follow it. Reference it.

**Start with Week 1 entities. Build piece by piece.**

Good luck! ??

