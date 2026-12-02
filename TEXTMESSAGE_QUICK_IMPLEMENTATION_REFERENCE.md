# Text Message System: Quick Implementation Reference

## ?? PROJECT STRUCTURE

```
src/vectorapp.Core/
??? TextMessaging/
?   ??? Entities/
?   ?   ??? TextMessage.cs                    (Core message entity)
?   ?   ??? TextMessageOutbox.cs              (Outbound queue)
?   ?   ??? TextMessageInbox.cs               (Inbound queue)
?   ?   ??? TextMessageStatusCallback.cs      (Status tracking)
?   ??? Configuration/
?       ??? TextMessagingConfig.cs            (Settings)

src/vectorapp.Application/
??? TextMessaging/
?   ??? TextMessagesAppService.cs             (Main business logic)
?   ??? Jobs/
?   ?   ??? SendQueuedTextMessagesJob.cs      (Outbound processor)
?   ?   ??? ProcessInboundTextMessagesJob.cs  (Inbound processor)
?   ??? Webhooks/
?       ??? TwilioWebhookHandler.cs           (Webhook processor)

src/vectorapp.Web.Host/
??? Controllers/
?   ??? TextMessagesController.cs             (API endpoints)
?   ??? WebhooksController.cs                 (Twilio callbacks)

src/vectorapp.Application.Shared/
??? TextMessaging/
?   ??? Dtos/
?   ?   ??? SendTextMessageDto.cs             (Input)
?   ?   ??? TextMessageDto.cs                 (Output)
?   ?   ??? TextMessageStatusDto.cs           (Status)
?   ??? ITextMessagesAppService.cs
```

---

## ?? DATABASE ENTITIES TO CREATE

### 1. TextMessageOutbox (Outbound Queue)
```csharp
[Table("TextMessageOutbox")]
public class TextMessageOutbox : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }  // E.164 format
    
    [Required]
    public virtual string MessageBody { get; set; }
    
    [StringLength(50)]
    public virtual string Status { get; set; } = "Pending";  // Pending|Sending|Sent|Failed
    
    public virtual Guid? ConversationThreadId { get; set; }
    
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }
    
    public virtual int RetryCount { get; set; } = 0;
    public virtual int MaxRetries { get; set; } = 5;
    public virtual DateTime? NextRetryTime { get; set; }
    public virtual DateTime? SentTime { get; set; }
    
    [StringLength(1000)]
    public virtual string ErrorMessage { get; set; }
    
    [ForeignKey(nameof(ConversationThreadId))]
    public virtual CommunicationThread CommunicationThreadFk { get; set; }
}
```

### 2. TextMessageInbox (Inbound Queue)
```csharp
[Table("TextMessageInbox")]
public class TextMessageInbox : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }
    
    [Required]
    public virtual string MessageBody { get; set; }
    
    [StringLength(50)]
    public virtual string Status { get; set; } = "Received";  // Received|Processed
    
    [Required]
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }
    
    public virtual Guid? ConversationThreadId { get; set; }
    public virtual Guid? AssignedContactId { get; set; }
    
    [StringLength(50)]
    public virtual string ProcessingStatus { get; set; } = "Pending";  // Pending|Processed|Failed
    
    public virtual DateTime? ProcessedTime { get; set; }
    
    [ForeignKey(nameof(ConversationThreadId))]
    public virtual CommunicationThread CommunicationThreadFk { get; set; }
    
    [ForeignKey(nameof(AssignedContactId))]
    public virtual Contact AssignedContactFk { get; set; }
}
```

### 3. TextMessageStatusCallback (Status Tracking)
```csharp
[Table("TextMessageStatusCallbacks")]
public class TextMessageStatusCallback : Entity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    
    public virtual Guid TextMessageOutboxId { get; set; }
    
    [Required]
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }
    
    [Required]
    [StringLength(50)]
    public virtual string Status { get; set; }  // delivered|failed|undelivered
    
    [StringLength(10)]
    public virtual string ErrorCode { get; set; }
    
    public virtual DateTime CallbackTimestamp { get; set; }
    public virtual DateTime ProcessedTime { get; set; }
    
    [ForeignKey(nameof(TextMessageOutboxId))]
    public virtual TextMessageOutbox TextMessageOutboxFk { get; set; }
}
```

---

## ?? DTOs TO CREATE

### SendTextMessageDto (Input)
```csharp
public class SendTextMessageDto
{
    [Required]
    [StringLength(20)]
    public string RecipientPhoneNumber { get; set; }  // +1-555-0123
    
    [Required]
    [StringLength(160)]
    public string MessageBody { get; set; }
    
    public Guid? ConversationThreadId { get; set; }
    
    [StringLength(100)]
    public string MessageTag { get; set; }  // Optional: for categorization
}
```

### TextMessageDto (Output)
```csharp
public class TextMessageDto : EntityDto<Guid>
{
    public string PhoneNumber { get; set; }
    public string MessageBody { get; set; }
    public string MessageType { get; set; }  // Outbound|Inbound
    public string Status { get; set; }  // Pending|Sent|Delivered|Failed|Received
    public Guid? ConversationThreadId { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? SentTime { get; set; }
    public string ErrorMessage { get; set; }
    public int? RetryCount { get; set; }
    public string TwilioMessageSid { get; set; }
}
```

### TextMessageStatusDto (Status Query)
```csharp
public class TextMessageStatusDto
{
    public Guid MessageId { get; set; }
    public string PhoneNumber { get; set; }
    public string Status { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? SentTime { get; set; }
    public DateTime? DeliveredTime { get; set; }
    public string ErrorMessage { get; set; }
}
```

---

## ?? APP SERVICE METHODS

### TextMessagesAppService Interface
```csharp
public interface ITextMessagesAppService : IApplicationService
{
    // Outbound
    Task<TextMessageDto> SendTextMessageAsync(SendTextMessageDto input);
    Task<List<TextMessageDto>> GetPendingMessagesAsync();
    Task<TextMessageStatusDto> GetMessageStatusAsync(Guid messageId);
    Task<bool> ResendFailedMessageAsync(Guid messageOutboxId);
    
    // Inbound
    Task<TextMessageDto> ReceiveInboundMessageAsync(string phoneNumber, string body, string twilioSid);
    Task<List<TextMessageDto>> GetInboundMessagesAsync(Guid conversationThreadId);
    
    // Status
    Task UpdateMessageStatusAsync(string twilioSid, string status, string errorCode);
}
```

### Key Methods to Implement
```csharp
public async Task<TextMessageDto> SendTextMessageAsync(SendTextMessageDto input)
{
    // 1. Validate phone number
    // 2. Create TextMessage (linked to conversation thread)
    // 3. Create TextMessageOutbox (queue record)
    // 4. Publish to ESB (or set NextRetryTime = now)
    // 5. Return DTO
}

public void SendQueuedTextMessages()
{
    // Background job that:
    // 1. Finds pending messages (Status = "Pending", NextRetryTime <= now)
    // 2. Marks as "Sending"
    // 3. Calls Twilio API or publishes to ESB
    // 4. On success: Status = "Sent", TwilioMessageSid = response.sid
    // 5. On failure: Handle retry with exponential backoff
}

public async Task<TextMessageDto> ReceiveInboundMessageAsync(...)
{
    // Webhook handler that:
    // 1. Validates Twilio signature
    // 2. Extracts phone number and message
    // 3. Creates TextMessageInbox record
    // 4. Queues for processing
    // 5. Returns 200 OK immediately
}

public void ProcessInboundTextMessages()
{
    // Background job that:
    // 1. Finds pending inbox records
    // 2. Matches phone to Contact
    // 3. Matches phone to ConversationThread
    // 4. Creates TextMessage (Inbound type)
    // 5. Marks as "Processed"
}
```

---

## ?? HANGFIRE JOB REGISTRATION

In your `Startup.cs` or Module registration:

```csharp
// Register outbound job (every 30 seconds)
RecurringJob.AddOrUpdate<SendQueuedTextMessagesJob>(
    "send-queued-text-messages",
    job => job.SendQueuedMessages(),
    Cron.SecondInterval(30)
);

// Register inbound job (every 10 seconds)
RecurringJob.AddOrUpdate<ProcessInboundTextMessagesJob>(
    "process-inbound-text-messages",
    job => job.ProcessInboundMessages(),
    Cron.SecondInterval(10)
);

Logger.Info("Text messaging background jobs registered");
```

---

## ?? API ENDPOINTS

### TextMessagesController

```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TextMessagesController : ControllerBase
{
    private readonly ITextMessagesAppService _textMessagesAppService;
    
    // POST /api/text-messages/send
    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] SendTextMessageDto input)
    {
        var result = await _textMessagesAppService.SendTextMessageAsync(input);
        return Ok(result);
    }
    
    // GET /api/text-messages/status/{messageId}
    [HttpGet("status/{messageId}")]
    public async Task<IActionResult> GetStatus(Guid messageId)
    {
        var status = await _textMessagesAppService.GetMessageStatusAsync(messageId);
        return Ok(status);
    }
    
    // GET /api/text-messages/thread/{threadId}
    [HttpGet("thread/{threadId}")]
    public async Task<IActionResult> GetThreadMessages(Guid threadId)
    {
        // Return all messages (email, SMS, chat) in thread
        return Ok();
    }
    
    // POST /api/text-messages/{messageId}/resend
    [HttpPost("{messageId}/resend")]
    public async Task<IActionResult> ResendMessage(Guid messageId)
    {
        var result = await _textMessagesAppService.ResendFailedMessageAsync(messageId);
        return Ok(new { success = result });
    }
}
```

### WebhooksController (Twilio Callbacks)

```csharp
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]  // Twilio webhooks don't have auth
public class WebhooksController : ControllerBase
{
    private readonly ITextMessagesAppService _textMessagesAppService;
    private readonly ITwilioSignatureValidator _signatureValidator;
    
    // POST /api/webhooks/twilio/inbound
    [HttpPost("twilio/inbound")]
    public async Task<IActionResult> ReceiveInboundSms()
    {
        // 1. Validate Twilio signature
        // 2. Extract From, To, Body, MessageSid
        // 3. Call ReceiveInboundMessageAsync
        // 4. Return 200 OK (Twilio doesn't care about response)
        return Ok();
    }
    
    // POST /api/webhooks/twilio/status
    [HttpPost("twilio/status")]
    public async Task<IActionResult> ReceiveSmsStatus()
    {
        // 1. Validate signature
        // 2. Extract MessageSid, Status, ErrorCode
        // 3. Call UpdateMessageStatusAsync
        // 4. Return 200 OK
        return Ok();
    }
}
```

---

## ?? RETRY LOGIC EXAMPLE

```csharp
public void HandleRetry(TextMessageOutbox message, Exception ex)
{
    message.ErrorMessage = ex.Message;
    
    if (message.RetryCount >= message.MaxRetries)
    {
        // Give up
        message.Status = "Failed";
        message.NextRetryTime = null;
        Logger.Error($"Message failed after {message.MaxRetries} attempts");
    }
    else
    {
        // Schedule next retry
        // Backoff: 1, 2, 4, 8, 16 seconds (exponential)
        int secondsDelay = (int)Math.Pow(2, message.RetryCount);
        message.NextRetryTime = DateTime.UtcNow.AddSeconds(secondsDelay);
        message.Status = "Pending";
        Logger.Warn($"Retry scheduled in {secondsDelay} seconds");
    }
    
    _outboxRepository.Update(message);
}
```

---

## ??? TWILIO SIGNATURE VALIDATION

```csharp
public class TwilioSignatureValidator
{
    private readonly string _authToken;
    
    public TwilioSignatureValidator(IAppConfigurationAccessor config)
    {
        _authToken = config.Configuration["Twilio:AuthToken"];
    }
    
    public bool IsValidRequest(HttpRequest request, string url)
    {
        var signature = request.Headers["X-Twilio-Signature"].ToString();
        var twilio = new Twilio.Security.RequestValidator(_authToken);
        return twilio.Validate(url, request.Form.ToDictionary(x => x.Key, x => (object)x.Value.ToString()));
    }
}
```

---

## ?? MIGRATION SQL SNIPPET

```sql
-- TextMessageOutbox
CREATE TABLE TextMessageOutbox (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId INT,
    PhoneNumber NVARCHAR(20) NOT NULL,
    MessageBody NVARCHAR(MAX) NOT NULL,
    Status NVARCHAR(50) DEFAULT 'Pending',
    ConversationThreadId UNIQUEIDENTIFIER,
    TwilioMessageSid NVARCHAR(34),
    RetryCount INT DEFAULT 0,
    MaxRetries INT DEFAULT 5,
    NextRetryTime DATETIME2,
    SentTime DATETIME2,
    ErrorMessage NVARCHAR(1000),
    CreationTime DATETIME2 NOT NULL,
    CreatorUserId BIGINT,
    LastModificationTime DATETIME2,
    LastModifierUserId BIGINT,
    IsDeleted BIT DEFAULT 0,
    DeletionTime DATETIME2,
    DeleterUserId BIGINT,
    INDEX IX_Status_NextRetry (Status, NextRetryTime),
    INDEX IX_TwilioSid (TwilioMessageSid),
    INDEX IX_ThreadId (ConversationThreadId)
);

-- Similar for TextMessageInbox and TextMessageStatusCallback
```

---

## ?? TESTING CHECKLIST

- [ ] Create TextMessageOutbox record
- [ ] Verify status = "Pending"
- [ ] Run SendQueuedTextMessagesJob manually
- [ ] Verify Twilio API was called
- [ ] Verify SentTime was updated
- [ ] Simulate Twilio failure
- [ ] Verify retry is scheduled
- [ ] Verify exponential backoff
- [ ] Test max retries exceeded
- [ ] Test webhook signature validation
- [ ] Test inbound message receipt
- [ ] Test phone number matching

---

## ? GO-LIVE CHECKLIST

- [ ] All 3 entities created & migrated
- [ ] All 3 DTOs created
- [ ] AppService implemented
- [ ] Both background jobs implemented & registered
- [ ] Both controllers implemented
- [ ] Twilio signature validation working
- [ ] Unit tests passing
- [ ] Integration tests passing
- [ ] Load tested (can handle concurrent messages)
- [ ] Error handling comprehensive
- [ ] Logging comprehensive
- [ ] Documentation complete
- [ ] Admin UI for resend (optional but recommended)

