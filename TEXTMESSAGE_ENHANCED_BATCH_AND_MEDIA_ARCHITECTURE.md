# Text Message System: Enhanced Architecture with Batch Processing & Media Support

## ?? OVERVIEW: What's Changed

### New Capabilities Added
1. **Tenant-Isolated Queuing** - Separate queues per tenant to prevent noisy neighbor problem
2. **Batch vs Realtime Sending** - Configurable per-tenant strategy
3. **Native Media Support** - Images/files embedded in TextMessage entity
4. **ESB Topic-Based Routing** - Event-driven architecture for flexibility

---

## ?? ARCHITECTURE DIAGRAM: Batch vs Realtime

```
????????????????????????????????????????????????????????????????
?                    API LAYER                                 ?
?                  Text Send Request                           ?
?  POST /api/text-messages/send                               ?
?  {                                                           ?
?    phoneNumber: "+1-555-0123",                             ?
?    messageBody: "Hello!",                                  ?
?    mediaFiles: [                                            ?
?      { contentType: "image/png", data: "base64..." }       ?
?    ]                                                        ?
?  }                                                          ?
????????????????????????????????????????????????????????????
                     ?
                     ?
????????????????????????????????????????????????????????????????
?           TextMessagesAppService                             ?
?                                                              ?
?  1. Validate request                                         ?
?  2. Parse media (embed in message)                           ?
?  3. Determine tenant sending strategy                        ?
?  4. Route to appropriate queue                              ?
????????????????????????????????????????????????????????????
                     ?
         ?????????????????????????
         ?                       ?
    REALTIME              BATCH  ?
    TENANT                TENANT ?
         ?                       ?
         ?                       ?
???????????????????  ????????????????????????
? TextMessageOut  ?  ? TextMessageOutbox    ?
? box_Realtime    ?  ? _Batched             ?
?                 ?  ?                      ?
? TenantId: 1     ?  ? TenantId: 2,3,4,5..  ?
? Priority: HIGH  ?  ? Priority: NORMAL     ?
?                 ?  ? BatchId: guid        ?
? NextRetryTime   ?  ? BatchSize: 100       ?
? = immediate     ?  ? NextRetryTime        ?
?                 ?  ? = +5 minutes         ?
???????????????????  ????????????????????????
         ?                      ?
         ? (Every 10 sec)       ? (Every 5 min)
         ?                      ?
         ?                      ?
???????????????????  ????????????????????????
? ProcessReal     ?  ? ProcessBatch         ?
? timeSendJob     ?  ? SenderJob            ?
? (Per Tenant)    ?  ? (Per Tenant)         ?
?                 ?  ?                      ?
? 1. Get pending  ?  ? 1. Get batch         ?
? 2. Limit to 100 ?  ? 2. Send all in batch ?
?    per job      ?  ? 3. Single retry if   ?
? 3. Send via     ?  ?    whole batch fails ?
?    ESB/Twilio   ?  ? 4. Track individual  ?
? 4. Immediate    ?  ?    success/failure   ?
?    retry on     ?  ? 5. Report results    ?
?    failure      ?  ?                      ?
???????????????????  ????????????????????????
         ?                      ?
         ????????????????????????
                    ?
                    ?
         ???????????????????????????
         ?  ESB (RabbitMQ Topics)  ?
         ???????????????????????????
         ? Topic:                  ?
         ? textmessages.send       ?
         ?                         ?
         ? Event payload:          ?
         ? {                       ?
         ?   messageId: guid       ?
         ?   tenantId: 1           ?
         ?   phoneNumber: "..."    ?
         ?   body: "..."           ?
         ?   mediaFiles: [{        ?
         ?     contentType: "...",?
         ?     data: "base64..." ?
         ?   }]                    ?
         ?   batchId: guid (opt)   ?
         ?   priority: realtime    ?
         ? }                       ?
         ???????????????????????????
                      ?
                      ?
         ???????????????????????????
         ?  SMS Provider Service   ?
         ?  (Consumes from ESB)    ?
         ?                         ?
         ?  1. Extract media       ?
         ?  2. Upload to Twilio    ?
         ?  3. Send SMS with media ?
         ?  4. Return SID          ?
         ?  5. Publish result      ?
         ???????????????????????????
                      ?
                      ?
         ???????????????????????????
         ?  Twilio API             ?
         ?                         ?
         ?  Sends SMS + media      ?
         ?  to customer            ?
         ???????????????????????????
```

---

## ?? CORE CONCEPTS

### 1. Tenant-Isolated Queues

**Problem Solved:**
- High-volume tenant A doesn't starve tenant B's messages
- Each tenant has its own processing schedule
- Fair resource allocation

**Solution:**
```
TextMessageOutbox_Realtime
?? TenantId: 1 (High priority, immediate send)
?? TenantId: 1 (High priority, immediate send)
?? TenantId: 1 (High priority, immediate send)

TextMessageOutbox_Batched
?? BatchId: "batch-001" (TenantId: 2, 50 messages)
?? BatchId: "batch-002" (TenantId: 3, 75 messages)
?? BatchId: "batch-003" (TenantId: 4, 25 messages)
?? BatchId: "batch-004" (TenantId: 2, 100 messages)
```

**Why Two Tables?**
- Clean separation of concerns
- Different processing schedules
- Different retry strategies
- Easy to monitor/debug each strategy
- Can disable batching temporarily without affecting realtime

---

### 2. Batch vs Realtime Strategy

#### REALTIME Sending (High Priority)
```
Use Case: Critical notifications, alerts, time-sensitive messages

Flow:
1. Message arrives
2. Immediate queue to TextMessageOutbox_Realtime
3. Background job runs EVERY 10 SECONDS
4. Finds all messages for tenant
5. Sends immediately (max 100 per job run to avoid spikes)
6. Retries on failure (exponential backoff: 1, 2, 4, 8, 16 seconds)

Characteristics:
? Fast (within 10 seconds)
? High throughput support
? Quick failures detected
? More ESB messages
? Higher Twilio API load

Tenant Strategy: opt-in, usually reserved for premium tenants
```

#### BATCHED Sending (Standard Priority)
```
Use Case: Regular messages, marketing, standard notifications

Flow:
1. Message arrives
2. Queued to TextMessageOutbox_Batched with BatchId
3. Background job runs EVERY 5 MINUTES
4. Groups messages by BatchId (max 100 per batch)
5. Sends entire batch as one unit
6. If batch fails, all retry together
7. Reports success/failure per message

Characteristics:
? Efficient (1 message to ESB = 100 SMS)
? Lower ESB load
? Lower API call rate
? Predictable scheduling
? Slower (up to 5 minutes delay)
? Batch-level retry (all retry if one fails)

Tenant Strategy: default for most tenants
```

---

### 3. Media/Image Handling (Embedded in TextMessage)

**Design Decision: Embedded, Not Separate**

```csharp
// ONE entity, embedded media
public class TextMessage
{
    public Guid Id { get; set; }
    public string PhoneNumber { get; set; }
    public string MessageBody { get; set; }
    
    // NEW: Media embedded directly
    public virtual List<MessageMedia> MediaFiles { get; set; }
    
    public MessageType MessageType { get; set; }  // Outbound|Inbound
    public string Status { get; set; }  // Pending|Sent|Delivered|Failed
    
    // ... other properties
}

// Media as owned entity (EF Core)
public class MessageMedia
{
    public Guid Id { get; set; }
    
    // File info
    [Required]
    [StringLength(100)]
    public string FileName { get; set; }  // "photo.jpg"
    
    [Required]
    [StringLength(50)]
    public string ContentType { get; set; }  // "image/jpeg", "video/mp4"
    
    // Data storage (2 options)
    [MaxLength(10_000_000)]  // 10 MB max per file
    public byte[] BinaryData { get; set; }  // Direct storage
    
    // OR (for large files)
    [StringLength(500)]
    public string StorageUrl { get; set; }  // S3/Blob reference
    
    // Media metadata
    public long FileSizeBytes { get; set; }
    public int? ImageWidth { get; set; }    // For images
    public int? ImageHeight { get; set; }   // For images
    public int? DurationSeconds { get; set; }  // For video
    
    // Twilio response
    [StringLength(100)]
    public string TwilioMediaSid { get; set; }  // "CA123..."
    
    public string TwilioMediaUrl { get; set; }  // URL after sent
    
    // Status
    public string UploadStatus { get; set; }  // Pending|Uploaded|Failed
    public string DeliveryStatus { get; set; }  // Pending|Delivered|Failed
    
    public DateTime? UploadedTime { get; set; }
    
    // Error tracking
    public string ErrorMessage { get; set; }
    
    // Navigation
    public Guid TextMessageId { get; set; }
    public virtual TextMessage TextMessageFk { get; set; }
}
```

**Why Embedded?**
- Messages with media are still ONE logical unit
- No separate queries needed
- Media is part of conversation
- Simpler domain model
- Twilio accepts media in same API call

**Media Storage Strategy:**
- **Small files (< 1 MB):** Store in database (BinaryData)
- **Large files:** Upload to Azure Blob, store URL
- **User configurable:** Per-tenant setting

---

## ?? ESB Topics vs Tables

### Queue Structure (NOT tables, but ESB topics)

```
RabbitMQ / Service Bus Topics:

textmessages.realtime
?? Event: SendOutboundSmsRealtime
?  Routing: By TenantId for fair distribution
?  Priority: High
?  TTL: 30 seconds
?
textmessages.batched
?? Event: SendOutboundSmsBatched
?  Routing: By BatchId (groups 100 messages)
?  Priority: Normal
?  TTL: 5 minutes
?
textmessages.inbound
?? Event: ReceiveInboundSms
?  Routing: All inbound
?  Priority: Normal
?
textmessages.results
?? Event: SmsSendResult
?  Routing: Subscribe to completion
?  Priority: Normal
```

### Database Tables (persist state)

```
TextMessageOutbox_Realtime
?? For realtime sends
?? Quick lookup by: Status, NextRetryTime, TenantId
?? Deleted after confirmed sent
?? Reprocess on job failure

TextMessageOutbox_Batched
?? For batched sends
?? Quick lookup by: Status, BatchId, TenantId
?? Deleted after batch confirmed sent
?? Reprocess if batch fails

TextMessageInbox
?? Received messages (both realtime & batched received same way)
?? Quick lookup by: Status, TenantId, ProcessingStatus

TextMessage (Main entity in conversation)
?? Core message (persistent record)
?? Linked by: ConversationThreadId
?? Contains: All media files
?? Final status after all retries complete
```

---

## ??? Complete Entity Definitions

### TextMessage (Main Conversation Entity)

```csharp
[Table("TextMessages")]
[Index(nameof(ConversationThreadId))]
[Index(nameof(CreationTime))]
[Index(nameof(TenantId))]
public class TextMessage : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }  // E.164 format
    
    [Required]
    public virtual string MessageBody { get; set; }
    
    // NEW: Embedded media
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual List<MessageMedia> MediaFiles { get; set; } = new();
    
    [Required]
    [StringLength(50)]
    public virtual string MessageType { get; set; }  // Outbound|Inbound
    
    [Required]
    [StringLength(50)]
    public virtual string Status { get; set; }  // Pending|Sent|Delivered|Failed|Received
    
    public virtual Guid? ConversationThreadId { get; set; }
    
    [ForeignKey(nameof(ConversationThreadId))]
    public virtual CommunicationThread ConversationThreadFk { get; set; }
    
    // Twilio tracking
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }
    
    public virtual DateTime? SentTime { get; set; }
    public virtual DateTime? DeliveredTime { get; set; }
    
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }
    
    // Navigation
    public virtual ICollection<MessageMedia> MessageMediaCollection { get; set; }
}
```

### MessageMedia (Owned Entity)

```csharp
[Table("MessageMedia")]
[Index(nameof(TextMessageId))]
public class MessageMedia : Entity<Guid>
{
    [Required]
    [StringLength(100)]
    public virtual string FileName { get; set; }
    
    [Required]
    [StringLength(50)]
    public virtual string ContentType { get; set; }  // image/jpeg, video/mp4, etc.
    
    // Storage options
    [MaxLength(10_000_000)]  // 10 MB
    public virtual byte[] BinaryData { get; set; }
    
    [StringLength(500)]
    public virtual string StorageUrl { get; set; }  // Azure Blob URL
    
    // Metadata
    public virtual long FileSizeBytes { get; set; }
    public virtual int? ImageWidth { get; set; }
    public virtual int? ImageHeight { get; set; }
    public virtual int? DurationSeconds { get; set; }
    
    // Twilio info
    [StringLength(100)]
    public virtual string TwilioMediaSid { get; set; }  // CA123...
    
    public virtual string TwilioMediaUrl { get; set; }  // URL after upload
    
    // Status tracking
    [StringLength(50)]
    public virtual string UploadStatus { get; set; }  // Pending|Uploaded|Failed
    
    [StringLength(50)]
    public virtual string DeliveryStatus { get; set; }  // Pending|Delivered|Failed
    
    public virtual DateTime? UploadedTime { get; set; }
    
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }
    
    // Navigation
    public virtual Guid TextMessageId { get; set; }
    
    [ForeignKey(nameof(TextMessageId))]
    public virtual TextMessage TextMessageFk { get; set; }
}
```

### TextMessageOutbox_Realtime

```csharp
[Table("TextMessageOutbox_Realtime")]
[Index(nameof(Status), nameof(NextRetryTime))]
[Index(nameof(TenantId))]
[Index(nameof(CreationTime))]
public class TextMessageOutboxRealtime : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }
    
    [Required]
    public virtual string MessageBody { get; set; }
    
    // Media as JSON (serialized list of MessageMedia)
    public virtual string MediaFilesJson { get; set; }
    
    [StringLength(50)]
    public virtual string Status { get; set; }  // Pending|Sending|Sent|Failed
    
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }
    
    public virtual int RetryCount { get; set; } = 0;
    public virtual int MaxRetries { get; set; } = 5;
    
    public virtual DateTime? NextRetryTime { get; set; }
    public virtual DateTime? SentTime { get; set; }
    
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }
    
    // Linking
    public virtual Guid? ConversationThreadId { get; set; }
    public virtual Guid? MainTextMessageId { get; set; }  // Link to conversation
    
    // Priority indicator
    public virtual int Priority { get; set; } = 10;  // 1-10, higher = earlier
    
    // New: Tenant processing control
    public virtual bool SkipTenantProcessing { get; set; } = false;
}
```

### TextMessageOutbox_Batched

```csharp
[Table("TextMessageOutbox_Batched")]
[Index(nameof(Status), nameof(NextRetryTime))]
[Index(nameof(TenantId))]
[Index(nameof(BatchId))]
[Index(nameof(CreationTime))]
public class TextMessageOutboxBatched : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    
    // Batch tracking
    [Required]
    public virtual Guid BatchId { get; set; }  // Groups messages together
    
    [StringLength(50)]
    public virtual string BatchStatus { get; set; }  // Pending|Sending|Sent|Failed
    
    public virtual int MessagesInBatch { get; set; }
    
    // Individual message info
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }
    
    [Required]
    public virtual string MessageBody { get; set; }
    
    // Media as JSON
    public virtual string MediaFilesJson { get; set; }
    
    [StringLength(50)]
    public virtual string Status { get; set; }  // Pending|Sent|Failed
    
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }
    
    public virtual int RetryCount { get; set; } = 0;
    public virtual int MaxRetries { get; set; } = 3;  // Batch retries fewer times
    
    public virtual DateTime? NextRetryTime { get; set; }
    public virtual DateTime? SentTime { get; set; }
    
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }
    
    // Linking
    public virtual Guid? ConversationThreadId { get; set; }
    public virtual Guid? MainTextMessageId { get; set; }
    
    // Batch config
    public virtual DateTime? BatchCreatedTime { get; set; }
    public virtual DateTime? BatchSentTime { get; set; }
}
```

---

## ?? Background Jobs (Updated)

### ProcessRealtimeSenderJob (Per-Tenant)

```csharp
[DisallowConcurrentExecution]
public class ProcessRealtimeSenderJob : ITransientDependency
{
    private readonly IRepository<TextMessageOutboxRealtime, Guid> _realtimeRepository;
    private readonly ITextMessagePublisher _publisher;
    
    public async Task SendRealtimeMessagesAsync()
    {
        // Group by tenant to ensure fair distribution
        var tenantGroups = _realtimeRepository
            .GetAll()
            .Where(m => m.Status == "Pending" && m.NextRetryTime <= UtcNow)
            .GroupBy(m => m.TenantId)
            .ToList();
        
        foreach (var tenantGroup in tenantGroups)
        {
            try
            {
                // Process each tenant's messages (max 100 per job run)
                var messages = tenantGroup
                    .OrderBy(m => m.Priority)
                    .ThenBy(m => m.NextRetryTime)
                    .Take(100)
                    .ToList();
                
                foreach (var message in messages)
                {
                    await ProcessRealtimeMessage(message);
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error processing realtime for tenant {tenantGroup.Key}: {ex.Message}", ex);
            }
        }
    }
    
    private async Task ProcessRealtimeMessage(TextMessageOutboxRealtime message)
    {
        try
        {
            message.Status = "Sending";
            message.RetryCount++;
            await _realtimeRepository.UpdateAsync(message);
            
            // Deserialize media
            var mediaFiles = DeserializeMediaFiles(message.MediaFilesJson);
            
            // Publish to ESB for immediate sending
            await _publisher.PublishOutboundSmsRealtimeAsync(new SendOutboundSmsRealtimeEvent
            {
                MessageId = message.Id,
                TenantId = message.TenantId,
                PhoneNumber = message.PhoneNumber,
                MessageBody = message.MessageBody,
                MediaFiles = mediaFiles,
                Priority = "high",
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            HandleSendFailure(message, ex);
        }
    }
}
```

### ProcessBatchSenderJob (Per-Tenant, Less Frequent)

```csharp
[DisallowConcurrentExecution]
public class ProcessBatchSenderJob : ITransientDependency
{
    private readonly IRepository<TextMessageOutboxBatched, Guid> _batchedRepository;
    private readonly ITextMessagePublisher _publisher;
    
    public async Task SendBatchedMessagesAsync()
    {
        // Group by BatchId (messages already grouped before insertion)
        var batches = _batchedRepository
            .GetAll()
            .Where(m => m.Status == "Pending" && m.NextRetryTime <= UtcNow)
            .GroupBy(m => m.BatchId)
            .ToList();
        
        foreach (var batch in batches)
        {
            try
            {
                var messages = batch.ToList();
                var batchId = messages.First().BatchId;
                var tenantId = messages.First().TenantId;
                
                // Send entire batch as one ESB event
                var batchEvent = new SendOutboundSmsBatchedEvent
                {
                    BatchId = batchId,
                    TenantId = tenantId,
                    Messages = messages.Select(m => new BatchMessageInfo
                    {
                        MessageId = m.Id,
                        PhoneNumber = m.PhoneNumber,
                        MessageBody = m.MessageBody,
                        MediaFiles = DeserializeMediaFiles(m.MediaFilesJson)
                    }).ToList(),
                    Timestamp = DateTime.UtcNow
                };
                
                // Publish batch to ESB
                await _publisher.PublishOutboundSmsBatchedAsync(batchEvent);
                
                // Mark all as sending
                foreach (var msg in messages)
                {
                    msg.Status = "Sending";
                    msg.BatchStatus = "Sending";
                    msg.RetryCount++;
                }
                
                await _batchedRepository.UpdateAsync(messages);
            }
            catch (Exception ex)
            {
                HandleBatchFailure(batch, ex);
            }
        }
    }
}
```

### Hangfire Registration (Updated)

```csharp
// Realtime: Every 10 seconds
RecurringJob.AddOrUpdate<ProcessRealtimeSenderJob>(
    "send-realtime-text-messages",
    job => job.SendRealtimeMessagesAsync(),
    Cron.SecondInterval(10)
);

// Batched: Every 5 minutes
RecurringJob.AddOrUpdate<ProcessBatchSenderJob>(
    "send-batched-text-messages",
    job => job.SendBatchedMessagesAsync(),
    Cron.MinuteInterval(5)
);
```

---

## ?? Tenant Configuration

### Per-Tenant Settings

```csharp
public class TextMessageTenantConfig
{
    public int TenantId { get; set; }
    
    // Strategy: realtime or batched
    public string SendingStrategy { get; set; }  // "realtime" | "batched" | "hybrid"
    
    // For hybrid:
    public int RealtimeLimitPerHour { get; set; } = 100;  // Free tier
    
    // Media storage
    public string MediaStorageType { get; set; }  // "database" | "blob" | "auto"
    public int MaxMediaSizeBytes { get; set; } = 5_000_000;  // 5 MB default
    
    // Batching config (if using batched)
    public int MaxMessagesPerBatch { get; set; } = 100;
    public int BatchWindowMinutes { get; set; } = 5;
    
    // Retry config
    public int MaxRetries { get; set; } = 5;
    public int RetryBackoffSeconds { get; set; } = 2;  // exponential
}
```

### Tenant Lookup in AppService

```csharp
public async Task<TextMessageDto> SendTextMessageAsync(SendTextMessageDto input)
{
    // 1. Get tenant config
    var config = await GetTenantConfig(AbpSession.TenantId);
    
    // 2. Validate media
    var mediaFiles = ValidateAndProcessMedia(input.MediaFiles, config);
    
    // 3. Create main TextMessage
    var textMessage = new TextMessage
    {
        PhoneNumber = input.PhoneNumber,
        MessageBody = input.MessageBody,
        MessageType = "Outbound",
        Status = "Pending",
        ConversationThreadId = input.ConversationThreadId,
        TenantId = AbpSession.TenantId,
        MessageMediaCollection = mediaFiles
    };
    
    await _textMessageRepository.InsertAsync(textMessage);
    
    // 4. Queue based on tenant strategy
    if (config.SendingStrategy == "realtime")
    {
        await QueueForRealtimeSending(textMessage, mediaFiles);
    }
    else if (config.SendingStrategy == "batched")
    {
        await QueueForBatchedSending(textMessage, mediaFiles);
    }
    else if (config.SendingStrategy == "hybrid")
    {
        await QueueForHybridSending(textMessage, mediaFiles, config);
    }
    
    return new TextMessageDto { Id = textMessage.Id, Status = "Queued" };
}
```

---

## ?? Media Upload Flow

```
???????????????????????????
?  SendTextMessageAsync   ?
?  (with media files)     ?
???????????????????????????
             ?
             ?
???????????????????????????????????????
? ValidateAndProcessMedia             ?
?                                     ?
? 1. Validate file types (image/video)?
? 2. Check file sizes                 ?
? 3. Decode base64 if provided        ?
? 4. Determine storage strategy       ?
?    - Small (< 1MB): Binary          ?
?    - Large (>1MB): Blob storage     ?
? 5. Create MessageMedia entities     ?
???????????????????????????????????????
             ?
             ?
????????????????????????????????????????
? Create TextMessage                   ?
? + MessageMedia collection            ?
????????????????????????????????????????
             ?
             ?
????????????????????????????????????????
? Queue to Outbox (Realtime or Batch)  ?
? Serialize MediaFiles as JSON         ?
????????????????????????????????????????
             ?
             ?
????????????????????????????????????????
? Background Job (10s or 5min)         ?
?                                      ?
? 1. Read message + media              ?
? 2. If Blob storage: URL ready        ?
? 3. If Database: Upload to Twilio     ?
?    (or to Blob first)                ?
? 4. Create ESB event with media       ?
????????????????????????????????????????
             ?
             ?
????????????????????????????????????????
? ESB (Realtime or Batched topic)      ?
?                                      ?
? Event includes:                      ?
? - Message body                       ?
? - MediaFiles list with URLs          ?
? - Twilio auth (if needed)            ?
????????????????????????????????????????
             ?
             ?
????????????????????????????????????????
? SMS Provider Service (Consumer)      ?
?                                      ?
? 1. Get message + media URLs          ?
? 2. Call Twilio.SendAsync with media  ?
? 3. Twilio returns success + SIDs     ?
? 4. Publish result event              ?
????????????????????????????????????????
             ?
             ?
????????????????????????????????????????
? Update TextMessage & MessageMedia    ?
?                                      ?
? 1. Set TwilioMessageSid              ?
? 2. Set TwilioMediaSids               ?
? 3. Set TwilioMediaUrls               ?
? 4. Status: Sent                      ?
? 5. Delete from Outbox table          ?
????????????????????????????????????????
```

---

## ? Comparison: Batch vs Realtime

| Aspect | Realtime | Batched |
|--------|----------|---------|
| **Processing Frequency** | Every 10 seconds | Every 5 minutes |
| **Messages Per Job** | Max 100 per tenant | All in batch |
| **ESB Events** | 1 per message | 1 per 100 messages |
| **Twilio API Calls** | 1 per message | Grouped calls |
| **Latency** | < 10 seconds | < 5 minutes |
| **Resource Usage** | Higher CPU | Lower CPU |
| **Retry Strategy** | Per-message exponential | Per-batch |
| **Use Case** | Premium/alerts | Standard/volume |
| **Cost** | Higher (more API calls) | Lower (fewer API calls) |
| **Isolation** | Per-tenant fair share | Per-tenant batch groups |
| **Media Handling** | Immediate upload | Batch upload |
| **Fairness** | Excellent (max 100/tenant) | Good (per-batch isolation) |

---

## ?? Configuration (appsettings.json)

```json
{
  "TextMessaging": {
    "Strategies": {
      "Default": "batched",
      "RealtimeInterval": 10,
      "BatchedInterval": 300,
      "MaxMessagesPerRealtimeJob": 100,
      "MaxMessagesPerBatch": 100
    },
    "Media": {
      "StorageType": "auto",
      "DatabaseMaxSizeBytes": 1000000,
      "BlobMaxSizeBytes": 10000000,
      "AllowedContentTypes": [
        "image/jpeg",
        "image/png",
        "image/gif",
        "video/mp4",
        "audio/mpeg"
      ]
    },
    "Tenants": {
      "DefaultStrategy": "batched",
      "1": {
        "SendingStrategy": "realtime",
        "MediaStorageType": "blob"
      },
      "2": {
        "SendingStrategy": "batched",
        "MediaStorageType": "database"
      }
    }
  }
}
```

---

## ?? Database Indexes for Performance

```sql
-- TextMessageOutbox_Realtime
CREATE INDEX IX_Realtime_Status_Retry ON TextMessageOutbox_Realtime(Status, NextRetryTime);
CREATE INDEX IX_Realtime_Tenant ON TextMessageOutbox_Realtime(TenantId, Status);
CREATE INDEX IX_Realtime_Created ON TextMessageOutbox_Realtime(CreationTime DESC);

-- TextMessageOutbox_Batched
CREATE INDEX IX_Batched_Status_Retry ON TextMessageOutbox_Batched(Status, NextRetryTime);
CREATE INDEX IX_Batched_BatchId ON TextMessageOutbox_Batched(BatchId, TenantId);
CREATE INDEX IX_Batched_Tenant ON TextMessageOutbox_Batched(TenantId, BatchStatus);
CREATE INDEX IX_Batched_Created ON TextMessageOutbox_Batched(CreationTime DESC);

-- MessageMedia
CREATE INDEX IX_Media_TextMessage ON MessageMedia(TextMessageId);
CREATE INDEX IX_Media_UploadStatus ON MessageMedia(UploadStatus);
CREATE INDEX IX_Media_TwilioSid ON MessageMedia(TwilioMediaSid);

-- TextMessage
CREATE INDEX IX_TextMessage_Thread ON TextMessages(ConversationThreadId);
CREATE INDEX IX_TextMessage_Tenant ON TextMessages(TenantId);
CREATE INDEX IX_TextMessage_Status ON TextMessages(Status);
```

---

## ? Summary: Why This Architecture

? **No Noisy Neighbor Problem** - Each tenant queue isolated  
? **Fair Resource Allocation** - Per-tenant processing limits  
? **Flexible Scaling** - Realtime for premium, batch for standard  
? **Media Native** - Embedded in TextMessage, not separate  
? **Efficient ESB Usage** - 1 ESB event = 100 SMS  
? **Backward Compatible Not Needed** - Fresh start  
? **Observable** - Separate tables for separate concerns  
? **Testable** - Each strategy independently testable  

