# Text Message System: Complete Implementation Roadmap

## ??? PHASE-BY-PHASE BREAKDOWN

### ? WEEK 1: Foundation & Outbound Queue (15-20 hours)

#### Day 1-2: Database Schema & Entities (6 hours)

**Create:**
1. `TextMessageOutbox.cs` entity
2. `TextMessageInbox.cs` entity  
3. `TextMessageStatusCallback.cs` entity

**Files to create:**
```
src/vectorapp.Core/TextMessaging/Entities/
??? TextMessageOutbox.cs
??? TextMessageInbox.cs
??? TextMessageStatusCallback.cs
```

**Dependencies:**
- Reference `CommunicationThread` and `Contact` entities
- Add to `vectorappDbContext.cs`

**Estimated effort:** 3 hours

---

#### Day 2-3: Database Migration (2 hours)

```bash
cd src/vectorapp.EntityFrameworkCore
dotnet ef migrations add AddTextMessagingTables
dotnet ef database update
```

**What to verify:**
- [ ] Tables created in database
- [ ] Indexes created (status, nextretry, twiliosid)
- [ ] Foreign keys created
- [ ] Nullable columns correct

**Estimated effort:** 1-2 hours

---

#### Day 3-4: DTOs & Interfaces (4 hours)

**Create:**
```
src/vectorapp.Application.Shared/TextMessaging/
??? Dtos/
?   ??? SendTextMessageDto.cs
?   ??? TextMessageDto.cs
?   ??? TextMessageStatusDto.cs
?   ??? ReceiveInboundSmsDto.cs
??? ITextMessagesAppService.cs
```

**What to include:**
- Validation attributes (Required, StringLength, Phone)
- Clear property names
- XML documentation
- Error codes/messages

**Estimated effort:** 2 hours

---

#### Day 4-5: AppService Core Methods (6 hours)

**Create:**
```
src/vectorapp.Application/TextMessaging/
??? TextMessagesAppService.cs
```

**Methods to implement:**
1. `SendTextMessageAsync()` - Queue outbound message
2. `GetMessageStatusAsync()` - Get message status
3. `GetPendingMessagesAsync()` - List pending messages
4. `ResendFailedMessageAsync()` - Resend failed
5. `ReceiveInboundMessageAsync()` - Queue inbound
6. `UpdateMessageStatusAsync()` - Update from callback

**Key logic:**
- Validate phone numbers (E.164 format)
- Create TextMessageOutbox record
- Set NextRetryTime = UtcNow (immediate)
- Log all operations
- Handle exceptions

**Estimated effort:** 4-6 hours

---

#### Day 5: Background Job - Outbound (4 hours)

**Create:**
```
src/vectorapp.Application/TextMessaging/Jobs/
??? SendQueuedTextMessagesJob.cs
```

**Implementation:**
```csharp
[DisallowConcurrentExecution]
public class SendQueuedTextMessagesJob : ITransientDependency
{
    public void SendQueuedMessages()
    {
        // 1. Get pending messages
        var pendingMessages = _outboxRepository
            .GetAll()
            .Where(m => m.Status == "Pending" && m.NextRetryTime <= UtcNow)
            .ToList();
        
        // 2. For each message
        foreach (var message in pendingMessages)
        {
            try
            {
                // 3. Mark as "Sending"
                message.Status = "Sending";
                message.RetryCount++;
                
                // 4. Send via Twilio
                var twilioResponse = await _twilioSmsSender.SendAsync(
                    message.PhoneNumber,
                    message.MessageBody
                );
                
                // 5. On success
                message.Status = "Sent";
                message.TwilioMessageSid = twilioResponse.Sid;
                message.SentTime = DateTime.UtcNow;
                message.ErrorMessage = null;
                message.NextRetryTime = null;
            }
            catch (Exception ex)
            {
                // 6. On failure - implement retry logic
                HandleRetry(message, ex);
            }
            
            // 7. Update database
            _outboxRepository.Update(message);
        }
    }
}
```

**Retry logic:**
```csharp
private void HandleRetry(TextMessageOutbox message, Exception ex)
{
    message.ErrorMessage = ex.Message;
    
    if (message.RetryCount >= message.MaxRetries)
    {
        message.Status = "Failed";
        message.NextRetryTime = null;
    }
    else
    {
        // Exponential backoff: 1, 2, 4, 8, 16 seconds
        int secondsDelay = (int)Math.Pow(2, message.RetryCount);
        message.NextRetryTime = DateTime.UtcNow.AddSeconds(secondsDelay);
        message.Status = "Pending";
    }
}
```

**Estimated effort:** 3-4 hours

---

#### Day 5: Hangfire Registration (1 hour)

**In `vectorappWebHostModule.cs`:**
```csharp
public override void Initialize()
{
    // ... existing code ...
    
    // Register text messaging background jobs
    RecurringJob.AddOrUpdate<SendQueuedTextMessagesJob>(
        "send-queued-text-messages",
        job => job.SendQueuedMessages(),
        Cron.SecondInterval(30)  // Every 30 seconds
    );
    
    Logger.Info("Text messaging background job registered");
}
```

**What to verify:**
- [ ] Job appears in Hangfire Dashboard
- [ ] Job executes every 30 seconds
- [ ] No errors in dashboard

**Estimated effort:** 1 hour

---

#### WEEK 1 DELIVERABLE
? **Outbound message queuing working end-to-end**
- User sends message via API
- Message queued to TextMessageOutbox
- Background job processes queue
- Message sent to Twilio
- Status updated in database

**Testing:**
```bash
# Manual test
POST /api/text-messages/send
{
  "recipientPhoneNumber": "+1-555-0123",
  "messageBody": "Test message",
  "conversationThreadId": "abc-123"
}

# Verify in database
SELECT * FROM TextMessageOutbox WHERE Status IN ('Pending', 'Sent', 'Failed')
```

---

### ? WEEK 2: Inbound Queue & Webhook Handler (12-15 hours)

#### Day 1-2: Inbound Processing Job (4 hours)

**Create:**
```
src/vectorapp.Application/TextMessaging/Jobs/
??? ProcessInboundTextMessagesJob.cs
```

**Logic:**
```csharp
[DisallowConcurrentExecution]
public class ProcessInboundTextMessagesJob : ITransientDependency
{
    public void ProcessInboundMessages()
    {
        // 1. Get pending inbound messages
        var pendingInbox = _inboxRepository
            .GetAll()
            .Where(m => m.ProcessingStatus == "Pending")
            .ToList();
        
        // 2. For each message
        foreach (var inbox in pendingInbox)
        {
            try
            {
                // 3. Match phone to Contact
                var contact = _contactRepository
                    .GetAll()
                    .FirstOrDefault(c => c.PhoneNumber == inbox.PhoneNumber);
                
                if (contact != null)
                {
                    inbox.AssignedContactId = contact.Id;
                    
                    // 4. Find or create ConversationThread
                    var thread = _threadRepository
                        .GetAll()
                        .FirstOrDefault(t => t.ContactId == contact.Id);
                    
                    if (thread == null)
                    {
                        thread = new CommunicationThread
                        {
                            ContactId = contact.Id,
                            ConversationStatus = "Open"
                        };
                        thread = await _threadRepository.InsertAsync(thread);
                    }
                    
                    inbox.ConversationThreadId = thread.Id;
                }
                
                // 5. Mark as processed
                inbox.ProcessingStatus = "Processed";
                inbox.ProcessedTime = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                inbox.ProcessingStatus = "Failed";
                Logger.Error($"Error processing inbound: {ex.Message}", ex);
            }
            
            await _inboxRepository.UpdateAsync(inbox);
        }
    }
}
```

**Register job:**
```csharp
RecurringJob.AddOrUpdate<ProcessInboundTextMessagesJob>(
    "process-inbound-text-messages",
    job => job.ProcessInboundMessages(),
    Cron.SecondInterval(10)  // Every 10 seconds
);
```

**Estimated effort:** 3-4 hours

---

#### Day 2-3: Webhook Handler (5 hours)

**Create:**
```
src/vectorapp.Web.Host/Controllers/
??? TextMessagingWebhooksController.cs
```

**Webhook signature validation:**
```csharp
[ApiController]
[Route("api/webhooks")]
[AllowAnonymous]  // Twilio doesn't have bearer token
public class TextMessagingWebhooksController : ControllerBase
{
    private readonly ITextMessagesAppService _appService;
    private readonly ITwilioSignatureValidator _validator;
    
    /// <summary>
    /// POST /api/webhooks/twilio/inbound-sms
    /// Receives incoming SMS messages from Twilio
    /// </summary>
    [HttpPost("twilio/inbound-sms")]
    public async Task<IActionResult> ReceiveInboundSms()
    {
        try
        {
            // 1. Validate Twilio signature
            var url = $"{Request.Scheme}://{Request.Host}{Request.Path}";
            var isValid = _validator.IsValidRequest(Request, url);
            
            if (!isValid)
            {
                Logger.Warn("Invalid Twilio signature");
                return Unauthorized();
            }
            
            // 2. Extract message data
            var from = Request.Form["From"];
            var body = Request.Form["Body"];
            var messageSid = Request.Form["MessageSid"];
            
            // 3. Queue inbound message
            await _appService.ReceiveInboundMessageAsync(
                new ReceiveInboundSmsDto
                {
                    PhoneNumber = from,
                    MessageBody = body,
                    TwilioMessageSid = messageSid
                }
            );
            
            // 4. Return 200 immediately (Twilio doesn't care about response)
            return Ok();
        }
        catch (Exception ex)
        {
            Logger.Error($"Error in inbound SMS webhook: {ex.Message}", ex);
            // Still return 200 so Twilio doesn't retry
            return Ok();
        }
    }
    
    /// <summary>
    /// POST /api/webhooks/twilio/sms-status
    /// Receives SMS delivery status updates from Twilio
    /// </summary>
    [HttpPost("twilio/sms-status")]
    public async Task<IActionResult> ReceiveSmsStatus()
    {
        try
        {
            var url = $"{Request.Scheme}://{Request.Host}{Request.Path}";
            var isValid = _validator.IsValidRequest(Request, url);
            
            if (!isValid)
            {
                Logger.Warn("Invalid Twilio signature");
                return Unauthorized();
            }
            
            // Extract status data
            var messageSid = Request.Form["MessageSid"];
            var status = Request.Form["MessageStatus"];  // delivered|failed
            var errorCode = Request.Form["ErrorCode"];
            
            // Update message status
            await _appService.UpdateMessageStatusAsync(messageSid, status, errorCode);
            
            return Ok();
        }
        catch (Exception ex)
        {
            Logger.Error($"Error in SMS status webhook: {ex.Message}", ex);
            return Ok();
        }
    }
}
```

**Signature validator:**
```csharp
public class TwilioSignatureValidator : ITransientDependency
{
    private readonly IAppConfigurationAccessor _config;
    
    public bool IsValidRequest(HttpRequest request, string url)
    {
        var authToken = _config.Configuration["Twilio:AuthToken"];
        var signature = request.Headers["X-Twilio-Signature"].ToString();
        var validator = new Twilio.Security.RequestValidator(authToken);
        
        // Combine form data for signature validation
        var dict = request.Form.ToDictionary(
            x => x.Key, 
            x => (object)x.Value.ToString()
        );
        
        return validator.Validate(url, dict);
    }
}
```

**Estimated effort:** 4-5 hours

---

#### Day 3-4: API Controllers (3 hours)

**Create:**
```
src/vectorapp.Web.Host/Controllers/
??? TextMessagesController.cs
```

**Endpoints:**
```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TextMessagesController : ControllerBase
{
    private readonly ITextMessagesAppService _appService;
    
    /// <summary>POST /api/text-messages/send</summary>
    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] SendTextMessageDto input)
    {
        var result = await _appService.SendTextMessageAsync(input);
        return Ok(result);
    }
    
    /// <summary>GET /api/text-messages/status/{messageId}</summary>
    [HttpGet("status/{messageId}")]
    public async Task<IActionResult> GetStatus(Guid messageId)
    {
        var status = await _appService.GetMessageStatusAsync(messageId);
        return Ok(status);
    }
    
    /// <summary>GET /api/text-messages/thread/{threadId}</summary>
    [HttpGet("thread/{threadId}")]
    public async Task<IActionResult> GetThreadMessages(Guid threadId)
    {
        var messages = await _appService.GetThreadMessagesAsync(threadId);
        return Ok(messages);
    }
    
    /// <summary>POST /api/text-messages/{messageId}/resend</summary>
    [HttpPost("{messageId}/resend")]
    [Authorize(AppPermissions.Pages_TextMessages_Resend)]
    public async Task<IActionResult> ResendMessage(Guid messageId)
    {
        var result = await _appService.ResendFailedMessageAsync(messageId);
        return Ok(new { success = result, message = "Message queued for resend" });
    }
}
```

**Estimated effort:** 2-3 hours

---

#### WEEK 2 DELIVERABLE
? **Inbound & webhook handling working**
- Twilio sends webhook to `/api/webhooks/twilio/inbound-sms`
- Message queued to TextMessageInbox
- Background job matches phone to contact
- Inbound message linked to conversation thread
- Status callbacks update message delivery status

**Testing:**
```bash
# Twilio console: Send inbound SMS to your number
# Verify in database:
SELECT * FROM TextMessageInbox WHERE ProcessingStatus = 'Processed'
SELECT * FROM TextMessageStatusCallbacks
```

---

### ? WEEK 3: ESB Integration (15-20 hours)

#### Day 1-2: RabbitMQ Setup (4 hours)

**Installation:**
```bash
# Docker (recommended)
docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management

# Then access dashboard at http://localhost:15672
# Default: guest/guest
```

**NuGet packages:**
```bash
dotnet add package RabbitMQ.Client
dotnet add package MassTransit
dotnet add package MassTransit.RabbitMQ
```

**Estimated effort:** 2 hours

---

#### Day 2-3: Message Contracts & Events (3 hours)

**Create:**
```
src/vectorapp.Application.Shared/TextMessaging/Events/
??? SendOutboundSmsEvent.cs
??? ReceiveInboundSmsEvent.cs
??? SmsSentEvent.cs
```

**Event definitions:**
```csharp
public class SendOutboundSmsEvent
{
    public Guid MessageId { get; set; }
    public string PhoneNumber { get; set; }
    public string Body { get; set; }
    public Guid? ConversationThreadId { get; set; }
    public DateTime Timestamp { get; set; }
}

public class ReceiveInboundSmsEvent
{
    public Guid MessageId { get; set; }
    public string PhoneNumber { get; set; }
    public string Body { get; set; }
    public string TwilioMessageSid { get; set; }
    public DateTime Timestamp { get; set; }
}

public class SmsSentEvent
{
    public Guid MessageId { get; set; }
    public string TwilioMessageSid { get; set; }
    public string Status { get; set; }
    public string ErrorCode { get; set; }
    public DateTime Timestamp { get; set; }
}
```

**Estimated effort:** 2-3 hours

---

#### Day 3-4: Message Publisher (5 hours)

**Create:**
```
src/vectorapp.Application/TextMessaging/Messaging/
??? ITextMessagePublisher.cs
??? RabbitMqTextMessagePublisher.cs
```

**Publisher interface:**
```csharp
public interface ITextMessagePublisher
{
    Task PublishOutboundSmsAsync(SendOutboundSmsEvent @event);
    Task PublishInboundSmsAsync(ReceiveInboundSmsEvent @event);
    Task PublishSmsSentAsync(SmsSentEvent @event);
}
```

**RabbitMQ implementation:**
```csharp
public class RabbitMqTextMessagePublisher : ITextMessagePublisher, ITransientDependency
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    
    public RabbitMqTextMessagePublisher(IAppConfigurationAccessor config)
    {
        var connectionString = config.Configuration["ESB:ConnectionString"];
        var factory = new ConnectionFactory() { Uri = new Uri(connectionString) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        
        // Declare queues
        _channel.QueueDeclare(
            queue: "textmessages.outbound",
            durable: true,
            exclusive: false,
            autoDelete: false
        );
        
        _channel.QueueDeclare(
            queue: "textmessages.inbound",
            durable: true,
            exclusive: false,
            autoDelete: false
        );
    }
    
    public async Task PublishOutboundSmsAsync(SendOutboundSmsEvent @event)
    {
        var json = JsonSerializer.Serialize(@event);
        var body = Encoding.UTF8.GetBytes(json);
        
        _channel.BasicPublish(
            exchange: "",
            routingKey: "textmessages.outbound",
            basicProperties: null,
            body: body
        );
        
        await Task.CompletedTask;
    }
}
```

**Estimated effort:** 4-5 hours

---

#### Day 4-5: Integrate Publisher with Job (3 hours)

**Modify `SendQueuedTextMessagesJob`:**
```csharp
public class SendQueuedTextMessagesJob : ITransientDependency
{
    private readonly ITextMessagePublisher _publisher;
    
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
                message.Status = "Sending";
                message.RetryCount++;
                
                // Publish to ESB instead of calling Twilio directly
                await _publisher.PublishOutboundSmsAsync(new SendOutboundSmsEvent
                {
                    MessageId = message.Id,
                    PhoneNumber = message.PhoneNumber,
                    Body = message.MessageBody,
                    ConversationThreadId = message.ConversationThreadId,
                    Timestamp = DateTime.UtcNow
                });
                
                // Don't mark as "Sent" yet - wait for ESB response
                // (or mark after ESB confirms - depends on architecture)
            }
            catch (Exception ex)
            {
                HandleRetry(message, ex);
            }
            
            await _outboxRepository.UpdateAsync(message);
        }
    }
}
```

**Estimated effort:** 2-3 hours

---

#### Day 5: Consumer Service (4 hours)

**Create:**
```
src/vectorapp.Application/TextMessaging/Messaging/
??? SmsConsumerService.cs
```

**Hosted service that consumes from RabbitMQ:**
```csharp
public class SmsConsumerService : IHostedService, ITransientDependency
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ITextMessagesAppService _appService;
    
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _channel.QueueDeclare(queue: "textmessages.outbound", durable: true);
        var consumer = new EventingBasicConsumer(_channel);
        
        consumer.Received += async (model, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var @event = JsonSerializer.Deserialize<SendOutboundSmsEvent>(json);
                
                // Send via Twilio
                var response = await _twilioSmsSender.SendAsync(
                    @event.PhoneNumber,
                    @event.Body
                );
                
                // Update outbox with response
                await _appService.UpdateMessageSentAsync(@event.MessageId, response.Sid);
                
                // Acknowledge message
                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                Logger.Error($"Error consuming SMS: {ex.Message}", ex);
                // Nack and re-queue for retry
                _channel.BasicNack(ea.DeliveryTag, false, true);
            }
        };
        
        _channel.BasicConsume(queue: "textmessages.outbound", consumer: consumer);
    }
    
    public async Task StopAsync(CancellationToken cancellationToken) { }
}
```

**Register in startup:**
```csharp
services.AddHostedService<SmsConsumerService>();
```

**Estimated effort:** 3-4 hours

---

#### WEEK 3 DELIVERABLE
? **ESB integration complete**
- Messages published to RabbitMQ
- Consumer service processes queue
- Twilio integration via ESB
- Dead-letter queue for failed messages
- Full message audit trail

**Testing:**
```bash
# Monitor RabbitMQ dashboard:
# http://localhost:15672 -> Queues tab
# Should see messages in "textmessages.outbound"
```

---

### ? WEEK 4: Status Tracking & Delivery Confirmations (8-10 hours)

#### Day 1-2: Status Callback Table Updates (3 hours)

**Already created in Week 1, now implement:**
```csharp
// In TextMessagesAppService
public async Task UpdateMessageStatusAsync(
    string twilioMessageSid, 
    string status, 
    string errorCode)
{
    try
    {
        // 1. Find outbox message by Twilio SID
        var outbox = await _outboxRepository
            .FirstOrDefaultAsync(m => m.TwilioMessageSid == twilioMessageSid);
        
        if (outbox == null)
        {
            Logger.Warn($"Could not find outbox for SID: {twilioMessageSid}");
            return;
        }
        
        // 2. Update status
        outbox.Status = status;
        await _outboxRepository.UpdateAsync(outbox);
        
        // 3. Create callback record for audit
        var callback = new TextMessageStatusCallback
        {
            TextMessageOutboxId = outbox.Id,
            TwilioMessageSid = twilioMessageSid,
            Status = status,
            ErrorCode = errorCode,
            CallbackTimestamp = DateTime.UtcNow,
            ProcessedTime = DateTime.UtcNow
        };
        
        await _callbackRepository.InsertAsync(callback);
        
        Logger.Info($"Message {twilioMessageSid} status updated: {status}");
    }
    catch (Exception ex)
    {
        Logger.Error($"Error updating message status: {ex.Message}", ex);
    }
}
```

**Estimated effort:** 2-3 hours

---

#### Day 2-3: Admin Dashboard (5 hours)

**Views needed:**
- Message queue (pending)
- Sent messages (successful)
- Failed messages (with resend button)
- Message history/audit log
- Status by time period

**Implement these queries:**
```csharp
// Pending messages
public async Task<List<TextMessageDto>> GetPendingMessagesAsync()
{
    return await _outboxRepository
        .GetAll()
        .Where(m => m.Status == "Pending")
        .OrderBy(m => m.NextRetryTime)
        .ToListAsync();
}

// Failed messages
public async Task<List<TextMessageDto>> GetFailedMessagesAsync()
{
    return await _outboxRepository
        .GetAll()
        .Where(m => m.Status == "Failed")
        .OrderByDescending(m => m.LastModificationTime)
        .ToListAsync();
}

// Message history
public async Task<PagedResultDto<TextMessageDto>> GetMessageHistoryAsync(
    GetMessageHistoryInput input)
{
    var query = _outboxRepository
        .GetAll()
        .WhereIf(input.Status.HasValue, m => m.Status == input.Status)
        .WhereIf(!string.IsNullOrEmpty(input.PhoneNumber), 
            m => m.PhoneNumber.Contains(input.PhoneNumber))
        .WhereIf(input.FromDate.HasValue, 
            m => m.CreationTime >= input.FromDate)
        .WhereIf(input.ToDate.HasValue, 
            m => m.CreationTime <= input.ToDate);
    
    var totalCount = await query.CountAsync();
    var items = await query
        .OrderByDescending(m => m.CreationTime)
        .PageBy(input)
        .ToListAsync();
    
    return new PagedResultDto<TextMessageDto>(totalCount, items);
}
```

**Estimated effort:** 4-5 hours

---

#### Day 4: Monitoring & Alerts (2 hours)

**Create metrics:**
```csharp
public class SmsMetricsService : ITransientDependency
{
    public async Task<SmsMetricsDto> GetMetricsAsync()
    {
        var total = await _outboxRepository.CountAsync();
        var pending = await _outboxRepository
            .CountAsync(m => m.Status == "Pending");
        var sent = await _outboxRepository
            .CountAsync(m => m.Status == "Sent");
        var failed = await _outboxRepository
            .CountAsync(m => m.Status == "Failed");
        
        return new SmsMetricsDto
        {
            TotalMessages = total,
            PendingMessages = pending,
            SentMessages = sent,
            FailedMessages = failed,
            SuccessRate = total > 0 ? (sent * 100) / total : 0
        };
    }
}
```

**Alert thresholds:**
- If failed messages > 10 ? Admin alert
- If pending > 1000 ? Queue backing up
- If error rate > 5% ? System issue

**Estimated effort:** 1-2 hours

---

#### WEEK 4 DELIVERABLE
? **Complete monitoring & admin experience**
- Admin dashboard showing queue status
- Can view pending, sent, failed messages
- Can resend failed messages
- Can view audit trail
- Alerts on high failure rates

---

### ? WEEK 5: Testing & Documentation (10 hours)

#### Day 1-2: Unit Tests (4 hours)

```csharp
public class TextMessagesAppService_SendAsync_Tests : TextMessagingTestBase
{
    [Fact]
    public async Task SendAsync_ShouldCreateOutbox_WhenValid()
    {
        // Arrange
        var input = new SendTextMessageDto
        {
            RecipientPhoneNumber = "+1-555-0123",
            MessageBody = "Test",
            ConversationThreadId = Guid.NewGuid()
        };
        
        // Act
        var result = await _appService.SendTextMessageAsync(input);
        
        // Assert
        Assert.NotNull(result);
        var outbox = await _outboxRepository.FirstOrDefaultAsync(m => m.Id == result.Id);
        Assert.NotNull(outbox);
        Assert.Equal("Pending", outbox.Status);
    }
    
    [Fact]
    public async Task SendAsync_ShouldFail_WhenInvalidPhoneNumber()
    {
        // Invalid phone number
        var input = new SendTextMessageDto
        {
            RecipientPhoneNumber = "invalid",
            MessageBody = "Test"
        };
        
        await Assert.ThrowsAsync<UserFriendlyException>(
            () => _appService.SendTextMessageAsync(input)
        );
    }
}
```

**Test coverage targets:**
- Send message validation
- Retry logic
- Status updates
- Webhook signature validation
- Inbound matching

**Estimated effort:** 4 hours

---

#### Day 2-3: Integration Tests (3 hours)

```csharp
public class TextMessagingIntegration_Tests : TextMessagingTestBase
{
    [Fact]
    public async Task SendAndReceive_CompleteFlow()
    {
        // 1. Create contact
        var contact = new Contact { PhoneNumber = "+1-555-0123" };
        await _contactRepository.InsertAsync(contact);
        
        // 2. Send message
        var sendResult = await _appService.SendTextMessageAsync(
            new SendTextMessageDto
            {
                RecipientPhoneNumber = "+1-555-0123",
                MessageBody = "Hello"
            }
        );
        
        // 3. Verify in outbox
        var outbox = await _outboxRepository.GetAsync(sendResult.Id);
        Assert.Equal("Pending", outbox.Status);
        
        // 4. Run background job
        await _sendJob.SendQueuedMessagesAsync();
        
        // 5. Mock Twilio response
        // (in real test, mock HttpClient or use WireMock)
        
        // 6. Verify sent
        outbox = await _outboxRepository.GetAsync(sendResult.Id);
        Assert.Equal("Sent", outbox.Status);
    }
}
```

**Estimated effort:** 2-3 hours

---

#### Day 3-4: Performance & Load Testing (2 hours)

```csharp
[Fact]
public async Task LoadTest_1000MessagesPerMinute()
{
    var tasks = new List<Task>();
    
    for (int i = 0; i < 1000; i++)
    {
        tasks.Add(_appService.SendTextMessageAsync(
            new SendTextMessageDto
            {
                RecipientPhoneNumber = $"+1-555-{i:0000}",
                MessageBody = "Test message"
            }
        ));
    }
    
    var sw = Stopwatch.StartNew();
    await Task.WhenAll(tasks);
    sw.Stop();
    
    // Should complete in < 5 seconds
    Assert.True(sw.ElapsedMilliseconds < 5000);
    
    // All should be queued
    var pending = await _outboxRepository.CountAsync(
        m => m.Status == "Pending"
    );
    Assert.Equal(1000, pending);
}
```

**Estimated effort:** 1-2 hours

---

#### Day 4-5: Documentation (3 hours)

**Create:**
- API documentation (Swagger comments)
- Admin guide (how to use dashboard)
- Troubleshooting guide
- Architecture diagram explanations
- Operational runbook

**Estimated effort:** 2-3 hours

---

#### WEEK 5 DELIVERABLE
? **Production-ready with comprehensive testing**
- Unit tests (80%+ coverage)
- Integration tests
- Load tests passing
- Performance acceptable
- Full documentation

---

## ?? COMPLETE TIMELINE SUMMARY

```
WEEK 1 (15-20 hrs)
??? Database schema & entities (6h)
??? Database migration (2h)
??? DTOs & interfaces (4h)
??? AppService core (6h)
??? Background job (4h)
??? Hangfire registration (1h)
    DELIVERABLE: ? Outbound queuing

WEEK 2 (12-15 hrs)
??? Inbound processing job (4h)
??? Webhook handler (5h)
??? API controllers (3h)
??? Integration testing (2h)
    DELIVERABLE: ? Inbound handling

WEEK 3 (15-20 hrs)
??? RabbitMQ setup (4h)
??? Message events (3h)
??? Publisher (5h)
??? Job integration (3h)
??? Consumer service (4h)
    DELIVERABLE: ? ESB integration

WEEK 4 (8-10 hrs)
??? Status callbacks (3h)
??? Admin dashboard (5h)
??? Monitoring/alerts (2h)
    DELIVERABLE: ? Full observability

WEEK 5 (10 hrs)
??? Unit tests (4h)
??? Integration tests (3h)
??? Load tests (2h)
??? Documentation (1h)
    DELIVERABLE: ? Production-ready

TOTAL: ~60-70 hours (~2 weeks full-time)
```

---

## ?? FAST-TRACK OPTION (1 WEEK)

**If you want it done ASAP:**

1. **Use simple background job first** (no ESB)
   - Skip RabbitMQ entirely for now
   - Call Twilio directly from job
   - Much faster to build & test

2. **Add ESB later** when you have:
   - Multiple SMS systems
   - Need for high throughput
   - Multiple geographic regions

3. **Week 1 Accelerated:**
   - Days 1-3: Entities + migrations + DTOs (10h)
   - Days 3-4: AppService (6h)
   - Day 5: Background job + webhooks + API (8h)
   - **Total: ~24 hours = 3 days full-time**

**Then add ESB in Week 2 when you have time.**

---

## ? FINAL CHECKLIST

Before going live:
- [ ] All entities created & migrated
- [ ] All DTOs created
- [ ] AppService fully implemented
- [ ] Both background jobs implemented
- [ ] Both API controllers working
- [ ] Webhook signature validation working
- [ ] Hangfire jobs running correctly
- [ ] Unit tests (80%+ coverage)
- [ ] Integration tests passing
- [ ] Load tests passing (1000 msg/min)
- [ ] Admin dashboard complete
- [ ] Monitoring/alerting set up
- [ ] Documentation complete
- [ ] Twilio testing with real account
- [ ] Production config in place
- [ ] Error handling comprehensive
- [ ] Logging at all key points
- [ ] Retry logic tested thoroughly
- [ ] Phone number validation working
- [ ] Multi-tenant isolation tested

---

## ?? REFERENCES

See these completed implementations for reference:
- `SendQueuedEmailsJob.cs` - Email queuing pattern
- `ExportJobsAppService.cs` - Complex async processing
- `TwilioSmsService.cs` - Twilio integration
- `EmailQueue` entity - Similar table pattern

These show proven patterns you can follow for text messaging.

