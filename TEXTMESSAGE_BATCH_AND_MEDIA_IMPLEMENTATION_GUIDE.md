# Implementation Guide: Batch Processing & Media Support

## ?? QUICK DECISION MATRIX

### When to Use Realtime
```
? Premium tier tenants
? Time-sensitive messages (alerts, OTPs, notifications)
? Low volume (< 1000/day)
? High SLA requirements
? Mission-critical communications
```

### When to Use Batched
```
? Standard tier tenants
? Regular marketing/updates
? High volume (> 10000/day)
? Cost-sensitive
? Can tolerate 5-minute delay
```

### When to Use Hybrid
```
? Tiered tenants with limits
? Example: 100 realtime/hour, rest batched
? Peak-hour throttling
? Budget-conscious enterprise
```

---

## ??? ENTITY DEFINITIONS (Complete, Ready to Code)

### 1. MessageMedia (Owned Entity)

```csharp
// File: src/vectorapp.Core/TextMessaging/Entities/MessageMedia.cs

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;

namespace vectorapp.TextMessaging.Entities;

/// <summary>
/// Media file attached to a text message (image, video, audio)
/// Owned entity - always accessed through TextMessage
/// Supports both database storage (small files) and blob storage (large files)
/// </summary>
[Table("MessageMedia")]
[Index(nameof(TextMessageId))]
[Index(nameof(UploadStatus))]
public class MessageMedia : Entity<Guid>
{
    /// <summary>
    /// Original filename with extension (e.g., "photo.jpg")
    /// </summary>
    [Required]
    [StringLength(100)]
    public virtual string FileName { get; set; }

    /// <summary>
    /// MIME type (e.g., "image/jpeg", "video/mp4", "audio/mpeg")
    /// </summary>
    [Required]
    [StringLength(50)]
    public virtual string ContentType { get; set; }

    /// <summary>
    /// Binary file data for small files (< 1 MB, stored in database)
    /// Use when MediaStorageType = "database" or automatically for small files
    /// </summary>
    [MaxLength(10_000_000)]  // 10 MB max
    public virtual byte[] BinaryData { get; set; }

    /// <summary>
    /// URL reference for large files stored in Azure Blob or S3
    /// Example: "https://storage.blob.core.windows.net/messages/123/photo.jpg"
    /// Use when file is too large for database or configured for blob storage
    /// </summary>
    [StringLength(500)]
    public virtual string StorageUrl { get; set; }

    /// <summary>
    /// File size in bytes (helps determine storage strategy)
    /// </summary>
    public virtual long FileSizeBytes { get; set; }

    /// <summary>
    /// Image width in pixels (metadata, populated on upload)
    /// </summary>
    public virtual int? ImageWidth { get; set; }

    /// <summary>
    /// Image height in pixels (metadata, populated on upload)
    /// </summary>
    public virtual int? ImageHeight { get; set; }

    /// <summary>
    /// Video/audio duration in seconds
    /// </summary>
    public virtual int? DurationSeconds { get; set; }

    /// <summary>
    /// Twilio media identifier after successful upload
    /// Example: "CA123456789abcdef123456789abcdef0"
    /// </summary>
    [StringLength(100)]
    public virtual string TwilioMediaSid { get; set; }

    /// <summary>
    /// Twilio URL where media is hosted after upload
    /// Used for downloading or viewing the media
    /// </summary>
    public virtual string TwilioMediaUrl { get; set; }

    /// <summary>
    /// Status of file upload to Twilio
    /// Values: Pending, Uploaded, Failed
    /// </summary>
    [StringLength(50)]
    public virtual string UploadStatus { get; set; } = "Pending";

    /// <summary>
    /// Delivery status of this specific media file
    /// Values: Pending, Delivered, Failed
    /// </summary>
    [StringLength(50)]
    public virtual string DeliveryStatus { get; set; } = "Pending";

    /// <summary>
    /// When file was successfully uploaded to Twilio
    /// </summary>
    public virtual DateTime? UploadedTime { get; set; }

    /// <summary>
    /// Error message if upload or delivery failed
    /// </summary>
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }

    /// <summary>
    /// Parent TextMessage ID
    /// </summary>
    public virtual Guid TextMessageId { get; set; }

    /// <summary>
    /// Navigation property to parent TextMessage
    /// </summary>
    [ForeignKey(nameof(TextMessageId))]
    public virtual TextMessage TextMessageFk { get; set; }
}
```

### 2. TextMessage (Updated with Media)

```csharp
// File: src/vectorapp.Core/TextMessaging/Entities/TextMessage.cs

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using vectorapp.Contactmanagement.Entities;

namespace vectorapp.TextMessaging.Entities;

/// <summary>
/// Text message in a conversation (SMS/MMS)
/// Core entity linking all related data:
/// - Message content
/// - Media files (images, videos)
/// - Delivery status
/// - Conversation thread
/// 
/// Two instances of this in queues:
/// - TextMessageOutbox_Realtime (for immediate send)
/// - TextMessageOutbox_Batched (for batched send)
/// Both get consolidated here after sending
/// </summary>
[Table("TextMessages")]
[Index(nameof(ConversationThreadId))]
[Index(nameof(CreationTime))]
[Index(nameof(TenantId))]
[Index(nameof(Status))]
public class TextMessage : FullAuditedEntity<Guid>, IMayHaveTenant
{
    /// <summary>
    /// Tenant ID for multi-tenant isolation
    /// </summary>
    public int? TenantId { get; set; }

    /// <summary>
    /// Phone number in E.164 format (e.g., "+1-555-0123")
    /// </summary>
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }

    /// <summary>
    /// SMS message body/text content
    /// </summary>
    [Required]
    public virtual string MessageBody { get; set; }

    /// <summary>
    /// Attached media files (images, videos, etc.)
    /// Owned collection - managed through TextMessage
    /// </summary>
    public virtual ICollection<MessageMedia> MediaFiles { get; set; }
        = new List<MessageMedia>();

    /// <summary>
    /// Message direction
    /// Values: Outbound (we send), Inbound (we receive)
    /// </summary>
    [Required]
    [StringLength(50)]
    public virtual string MessageType { get; set; }  // Outbound|Inbound

    /// <summary>
    /// Current message status
    /// Outbound: Pending -> Sent -> Delivered or Failed
    /// Inbound: Received -> Processed
    /// </summary>
    [Required]
    [StringLength(50)]
    public virtual string Status { get; set; }

    /// <summary>
    /// Links to conversation/thread this message belongs to
    /// </summary>
    public virtual Guid? ConversationThreadId { get; set; }

    [ForeignKey(nameof(ConversationThreadId))]
    public virtual CommunicationThread ConversationThreadFk { get; set; }

    /// <summary>
    /// Twilio message identifier
    /// Set after successful send to Twilio
    /// Example: "SM123456789abcdef123456789abcdef0"
    /// </summary>
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }

    /// <summary>
    /// When message was sent to Twilio
    /// </summary>
    public virtual DateTime? SentTime { get; set; }

    /// <summary>
    /// When Twilio confirmed delivery to phone
    /// Only set if status callback enabled
    /// </summary>
    public virtual DateTime? DeliveredTime { get; set; }

    /// <summary>
    /// Error message if sending failed
    /// Cleared when message succeeds
    /// </summary>
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }
}
```

### 3. TextMessageOutbox_Realtime

```csharp
// File: src/vectorapp.Core/TextMessaging/Entities/TextMessageOutboxRealtime.cs

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.TextMessaging.Entities;

/// <summary>
/// Queue for realtime SMS sending (immediate, per-message)
/// 
/// Processing: Every 10 seconds
/// Strategy: Fair per-tenant allocation (max 100 messages per tenant per job)
/// Retry: Exponential backoff per message
/// 
/// Use when:
/// - Premium/alert messages
/// - Needs to send within 10 seconds
/// - Volume is moderate
/// - High SLA requirements
/// 
/// Deleted after confirmed sent
/// </summary>
[Table("TextMessageOutbox_Realtime")]
[Index(nameof(Status), nameof(NextRetryTime))]
[Index(nameof(TenantId), nameof(Status))]
[Index(nameof(CreationTime))]
public class TextMessageOutboxRealtime : FullAuditedEntity<Guid>, IMayHaveTenant
{
    /// <summary>
    /// Tenant ID - ensures tenant isolation
    /// Background job respects per-tenant limits
    /// </summary>
    public int? TenantId { get; set; }

    /// <summary>
    /// Destination phone number (E.164 format)
    /// </summary>
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }

    /// <summary>
    /// Message body
    /// </summary>
    [Required]
    public virtual string MessageBody { get; set; }

    /// <summary>
    /// Media files as JSON (serialized MessageMedia list)
    /// Format: [{"fileName":"photo.jpg","contentType":"image/jpeg","binaryData":"base64..."}]
    /// Deserialized before sending
    /// </summary>
    public virtual string MediaFilesJson { get; set; }

    /// <summary>
    /// Current processing status
    /// Pending -> Sending -> Sent (or Failed)
    /// </summary>
    [StringLength(50)]
    public virtual string Status { get; set; } = "Pending";

    /// <summary>
    /// Twilio message ID after successful send
    /// </summary>
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }

    /// <summary>
    /// Number of send attempts
    /// Incremented each job run
    /// </summary>
    public virtual int RetryCount { get; set; } = 0;

    /// <summary>
    /// Maximum retry attempts before giving up
    /// Default: 5 for realtime (quick failure detection)
    /// </summary>
    public virtual int MaxRetries { get; set; } = 5;

    /// <summary>
    /// When to attempt next send
    /// Set on failure with exponential backoff
    /// Retry delays: 1, 2, 4, 8, 16 seconds
    /// </summary>
    public virtual DateTime? NextRetryTime { get; set; }

    /// <summary>
    /// When successfully sent to Twilio
    /// </summary>
    public virtual DateTime? SentTime { get; set; }

    /// <summary>
    /// Error message from last failed attempt
    /// </summary>
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }

    /// <summary>
    /// Links to conversation thread (optional)
    /// For later retrieval of full context
    /// </summary>
    public virtual Guid? ConversationThreadId { get; set; }

    /// <summary>
    /// Links to main TextMessage entity
    /// Created after sending confirmed
    /// </summary>
    public virtual Guid? MainTextMessageId { get; set; }

    /// <summary>
    /// Processing priority (1-10, higher = earlier)
    /// Used to prioritize critical messages
    /// </summary>
    public virtual int Priority { get; set; } = 10;

    /// <summary>
    /// If true, skip processing for this message
    /// (administrative flag for pause/halt)
    /// </summary>
    public virtual bool SkipTenantProcessing { get; set; } = false;
}
```

### 4. TextMessageOutbox_Batched

```csharp
// File: src/vectorapp.Core/TextMessaging/Entities/TextMessageOutboxBatched.cs

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.TextMessaging.Entities;

/// <summary>
/// Queue for batched SMS sending (grouped, efficient)
/// 
/// Processing: Every 5 minutes (configurable)
/// Strategy: Groups messages by BatchId (100 per batch)
/// Retry: Per-batch (all messages in batch retry together)
/// 
/// Use when:
/// - Standard messages
/// - Volume is high (> 1000/day)
/// - Cost-sensitive
/// - Can tolerate 5-minute delay
/// 
/// Multiple records per batch (one per phone number)
/// All records with same BatchId sent together
/// </summary>
[Table("TextMessageOutbox_Batched")]
[Index(nameof(Status), nameof(NextRetryTime))]
[Index(nameof(TenantId), nameof(BatchId))]
[Index(nameof(BatchId))]
[Index(nameof(CreationTime))]
public class TextMessageOutboxBatched : FullAuditedEntity<Guid>, IMayHaveTenant
{
    /// <summary>
    /// Tenant ID - ensures tenant isolation
    /// Messages from different tenants never batched together
    /// </summary>
    public int? TenantId { get; set; }

    /// <summary>
    /// Batch identifier (groups related messages)
    /// All records with same BatchId processed together
    /// Generated when first message added to batch
    /// </summary>
    [Required]
    public virtual Guid BatchId { get; set; }

    /// <summary>
    /// Status of the entire batch
    /// Pending -> Sending -> Sent (or Failed)
    /// All messages in batch share this status
    /// </summary>
    [StringLength(50)]
    public virtual string BatchStatus { get; set; } = "Pending";

    /// <summary>
    /// Total messages in this batch
    /// For informational/monitoring purposes
    /// </summary>
    public virtual int MessagesInBatch { get; set; }

    /// <summary>
    /// Destination phone number for this specific message
    /// </summary>
    [Required]
    [StringLength(20)]
    public virtual string PhoneNumber { get; set; }

    /// <summary>
    /// Message body for this specific message
    /// </summary>
    [Required]
    public virtual string MessageBody { get; set; }

    /// <summary>
    /// Media files as JSON (serialized MessageMedia list)
    /// Same format as realtime
    /// </summary>
    public virtual string MediaFilesJson { get; set; }

    /// <summary>
    /// Status of THIS specific message
    /// Can differ from BatchStatus if batch partially succeeds
    /// </summary>
    [StringLength(50)]
    public virtual string Status { get; set; } = "Pending";

    /// <summary>
    /// Twilio message ID for this message
    /// </summary>
    [StringLength(34)]
    public virtual string TwilioMessageSid { get; set; }

    /// <summary>
    /// Retry count for this batch
    /// (All messages in batch retry together)
    /// </summary>
    public virtual int RetryCount { get; set; } = 0;

    /// <summary>
    /// Max retries for batch (fewer than realtime)
    /// Default: 3 (batch failures are rarer)
    /// </summary>
    public virtual int MaxRetries { get; set; } = 3;

    /// <summary>
    /// When to retry the entire batch
    /// Set on batch failure, applies to all messages in batch
    /// </summary>
    public virtual DateTime? NextRetryTime { get; set; }

    /// <summary>
    /// When batch was sent
    /// Same for all messages in batch
    /// </summary>
    public virtual DateTime? SentTime { get; set; }

    /// <summary>
    /// Error message from batch-level failure
    /// NOT per-message errors
    /// </summary>
    [StringLength(500)]
    public virtual string ErrorMessage { get; set; }

    /// <summary>
    /// Links to conversation thread
    /// </summary>
    public virtual Guid? ConversationThreadId { get; set; }

    /// <summary>
    /// Links to main TextMessage entity
    /// </summary>
    public virtual Guid? MainTextMessageId { get; set; }

    /// <summary>
    /// When batch was created (marks start of batch window)
    /// </summary>
    public virtual DateTime? BatchCreatedTime { get; set; }

    /// <summary>
    /// When batch was actually sent
    /// </summary>
    public virtual DateTime? BatchSentTime { get; set; }
}
```

---

## ?? DTOs (Updated)

### SendTextMessageDto (with Media)

```csharp
// File: src/vectorapp.Application.Shared/TextMessaging/Dtos/SendTextMessageDto.cs

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.TextMessaging.Dtos;

/// <summary>
/// Request to send a text message (SMS/MMS)
/// Includes optional media files
/// </summary>
public class SendTextMessageDto
{
    /// <summary>
    /// Recipient phone number (E.164 format)
    /// Examples: +1-555-0123, +44-20-7946-0958
    /// </summary>
    [Required(ErrorMessage = "Phone number is required")]
    [StringLength(20)]
    [RegularExpression(@"^\+\d{1,3}-\d{1,14}$", 
        ErrorMessage = "Phone number must be in E.164 format (+1-555-0123)")]
    public string RecipientPhoneNumber { get; set; }

    /// <summary>
    /// Message text content
    /// SMS: typically 160 characters
    /// MMS: can be longer with media
    /// </summary>
    [Required(ErrorMessage = "Message body is required")]
    [StringLength(4096)]
    public string MessageBody { get; set; }

    /// <summary>
    /// Optional conversation thread ID
    /// Links this message to a conversation
    /// If null, creates new thread or finds existing
    /// </summary>
    public Guid? ConversationThreadId { get; set; }

    /// <summary>
    /// Media files to attach (images, videos, audio)
    /// </summary>
    public List<SendMediaFileDto> MediaFiles { get; set; }
        = new List<SendMediaFileDto>();

    /// <summary>
    /// Sending strategy override (optional)
    /// If null, uses tenant default (realtime/batched/hybrid)
    /// Values: "realtime", "batched", "hybrid"
    /// </summary>
    [StringLength(20)]
    public string SendingStrategyOverride { get; set; }
}

public class SendMediaFileDto
{
    /// <summary>
    /// Original filename (including extension)
    /// Used for display and download
    /// </summary>
    [Required]
    [StringLength(100)]
    public string FileName { get; set; }

    /// <summary>
    /// MIME type of the file
    /// Examples: image/jpeg, image/png, video/mp4, audio/mpeg
    /// </summary>
    [Required]
    [StringLength(50)]
    public string ContentType { get; set; }

    /// <summary>
    /// Base64-encoded file data
    /// System will decode and determine storage method
    /// Size limits: typically 5-10 MB per file
    /// </summary>
    [Required]
    public string Base64Data { get; set; }

    /// <summary>
    /// Optional metadata about the file
    /// Can include width, height, duration, etc.
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; }
        = new Dictionary<string, object>();
}
```

### TextMessageDto (Output)

```csharp
public class TextMessageDto
{
    public Guid Id { get; set; }
    
    public string PhoneNumber { get; set; }
    public string MessageBody { get; set; }
    
    // Media files
    public List<MessageMediaDto> MediaFiles { get; set; }
        = new List<MessageMediaDto>();
    
    public string MessageType { get; set; }  // Outbound|Inbound
    public string Status { get; set; }  // Pending|Sent|Delivered|Failed
    
    public Guid? ConversationThreadId { get; set; }
    
    public DateTime CreationTime { get; set; }
    public DateTime? SentTime { get; set; }
    public DateTime? DeliveredTime { get; set; }
    
    public string ErrorMessage { get; set; }
    
    public string TwilioMessageSid { get; set; }
}

public class MessageMediaDto
{
    public Guid Id { get; set; }
    
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    
    public int? ImageWidth { get; set; }
    public int? ImageHeight { get; set; }
    public int? DurationSeconds { get; set; }
    
    public string UploadStatus { get; set; }
    public string DeliveryStatus { get; set; }
    
    public string TwilioMediaSid { get; set; }
    public string TwilioMediaUrl { get; set; }
    
    public DateTime? UploadedTime { get; set; }
    public string ErrorMessage { get; set; }
}
```

---

## ?? Configuration (appsettings.json)

```json
{
  "TextMessaging": {
    "Strategies": {
      "Default": "batched",
      "RealtimeIntervalSeconds": 10,
      "BatchedIntervalSeconds": 300,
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
        "image/webp",
        "video/mp4",
        "video/quicktime",
        "audio/mpeg",
        "audio/wav"
      ],
      "EnableMediaPreview": true
    },
    "TenantDefaults": {
      "SendingStrategy": "batched",
      "MediaStorageType": "auto",
      "MaxMediaSizeBytes": 5000000,
      "MaxRetries": 5,
      "RetryBackoffSeconds": 2
    },
    "TenantOverrides": {
      "1": {
        "SendingStrategy": "realtime",
        "MediaStorageType": "blob",
        "MaxMediaSizeBytes": 10000000
      },
      "2": {
        "SendingStrategy": "hybrid",
        "RealtimeLimitPerHour": 100
      }
    }
  }
}
```

---

## ?? Database Migration SQL

```sql
-- MessageMedia table
CREATE TABLE MessageMedia (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TextMessageId UNIQUEIDENTIFIER NOT NULL,
    FileName NVARCHAR(100) NOT NULL,
    ContentType NVARCHAR(50) NOT NULL,
    BinaryData VARBINARY(MAX),
    StorageUrl NVARCHAR(500),
    FileSizeBytes BIGINT NOT NULL,
    ImageWidth INT,
    ImageHeight INT,
    DurationSeconds INT,
    TwilioMediaSid NVARCHAR(100),
    TwilioMediaUrl NVARCHAR(MAX),
    UploadStatus NVARCHAR(50) DEFAULT 'Pending',
    DeliveryStatus NVARCHAR(50) DEFAULT 'Pending',
    UploadedTime DATETIME2,
    ErrorMessage NVARCHAR(500),
    
    CONSTRAINT FK_MessageMedia_TextMessage 
        FOREIGN KEY (TextMessageId) REFERENCES TextMessages(Id),
    
    INDEX IX_Media_TextMessage (TextMessageId),
    INDEX IX_Media_UploadStatus (UploadStatus),
    INDEX IX_Media_TwilioSid (TwilioMediaSid)
);

-- Update TextMessages to include media reference (optional, but good for queries)
ALTER TABLE TextMessages ADD 
    HasMedia BIT DEFAULT 0;

CREATE INDEX IX_TextMessages_HasMedia ON TextMessages(HasMedia);

-- TextMessageOutbox_Realtime
CREATE TABLE TextMessageOutbox_Realtime (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId INT,
    PhoneNumber NVARCHAR(20) NOT NULL,
    MessageBody NVARCHAR(MAX) NOT NULL,
    MediaFilesJson NVARCHAR(MAX),
    Status NVARCHAR(50) DEFAULT 'Pending',
    TwilioMessageSid NVARCHAR(34),
    RetryCount INT DEFAULT 0,
    MaxRetries INT DEFAULT 5,
    NextRetryTime DATETIME2,
    SentTime DATETIME2,
    ErrorMessage NVARCHAR(500),
    ConversationThreadId UNIQUEIDENTIFIER,
    MainTextMessageId UNIQUEIDENTIFIER,
    Priority INT DEFAULT 10,
    SkipTenantProcessing BIT DEFAULT 0,
    CreationTime DATETIME2 NOT NULL,
    CreatorUserId BIGINT,
    LastModificationTime DATETIME2,
    LastModifierUserId BIGINT,
    IsDeleted BIT DEFAULT 0,
    DeletionTime DATETIME2,
    DeleterUserId BIGINT,
    
    INDEX IX_Realtime_Status_Retry (Status, NextRetryTime),
    INDEX IX_Realtime_Tenant (TenantId, Status),
    INDEX IX_Realtime_Created (CreationTime DESC)
);

-- TextMessageOutbox_Batched
CREATE TABLE TextMessageOutbox_Batched (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId INT,
    BatchId UNIQUEIDENTIFIER NOT NULL,
    BatchStatus NVARCHAR(50) DEFAULT 'Pending',
    MessagesInBatch INT,
    PhoneNumber NVARCHAR(20) NOT NULL,
    MessageBody NVARCHAR(MAX) NOT NULL,
    MediaFilesJson NVARCHAR(MAX),
    Status NVARCHAR(50) DEFAULT 'Pending',
    TwilioMessageSid NVARCHAR(34),
    RetryCount INT DEFAULT 0,
    MaxRetries INT DEFAULT 3,
    NextRetryTime DATETIME2,
    SentTime DATETIME2,
    ErrorMessage NVARCHAR(500),
    ConversationThreadId UNIQUEIDENTIFIER,
    MainTextMessageId UNIQUEIDENTIFIER,
    BatchCreatedTime DATETIME2,
    BatchSentTime DATETIME2,
    CreationTime DATETIME2 NOT NULL,
    CreatorUserId BIGINT,
    LastModificationTime DATETIME2,
    LastModifierUserId BIGINT,
    IsDeleted BIT DEFAULT 0,
    DeletionTime DATETIME2,
    DeleterUserId BIGINT,
    
    INDEX IX_Batched_Status_Retry (Status, NextRetryTime),
    INDEX IX_Batched_BatchId (BatchId, TenantId),
    INDEX IX_Batched_Tenant (TenantId, BatchStatus),
    INDEX IX_Batched_Created (CreationTime DESC)
);
```

---

## ? IMPLEMENTATION CHECKLIST

### Phase 1: Entities & Migration
- [ ] Create `MessageMedia.cs` entity
- [ ] Update `TextMessage.cs` with MediaFiles collection
- [ ] Create `TextMessageOutboxRealtime.cs`
- [ ] Create `TextMessageOutboxBatched.cs`
- [ ] Create EF Core migration
- [ ] Apply migration to database
- [ ] Verify tables created with correct indexes

### Phase 2: DTOs & Configuration
- [ ] Create `SendTextMessageDto.cs` with media
- [ ] Create `MessageMediaDto.cs`
- [ ] Create `TextMessageDto.cs`
- [ ] Add configuration to `appsettings.json`
- [ ] Create `TextMessageTenantConfig` class
- [ ] Create `ITextMessageConfigService`

### Phase 3: Media Handling
- [ ] Create `MediaValidationService`
- [ ] Create `MediaStorageService` (database + blob)
- [ ] Implement media file parsing (base64 ? bytes)
- [ ] Implement image metadata extraction (width, height)
- [ ] Implement video metadata extraction (duration)

### Phase 4: AppService
- [ ] Create `ITextMessagesAppService`
- [ ] Implement `SendTextMessageAsync()` with media support
- [ ] Implement `QueueForRealtimeSending()`
- [ ] Implement `QueueForBatchedSending()`
- [ ] Implement `QueueForHybridSending()`
- [ ] Implement media serialization/deserialization

### Phase 5: Background Jobs
- [ ] Create `ProcessRealtimeSenderJob` (per-tenant fairness)
- [ ] Create `ProcessBatchSenderJob` (batch grouping)
- [ ] Register jobs with Hangfire
- [ ] Implement retry logic (exponential backoff)
- [ ] Implement media file URL handling

### Phase 6: ESB Events
- [ ] Create `SendOutboundSmsRealtimeEvent`
- [ ] Create `SendOutboundSmsBatchedEvent`
- [ ] Create `ITextMessagePublisher`
- [ ] Implement `RabbitMqTextMessagePublisher`
- [ ] Define RabbitMQ topics/routing

### Phase 7: API Endpoints
- [ ] Create `TextMessagesController`
- [ ] Implement `POST /api/text-messages/send`
- [ ] Implement `GET /api/text-messages/status/{id}`
- [ ] Implement media upload validation
- [ ] Add error handling for large files

### Phase 8: Testing
- [ ] Unit tests for batch grouping logic
- [ ] Unit tests for media validation
- [ ] Integration tests for realtime sending
- [ ] Integration tests for batch sending
- [ ] Load tests (1000 messages/minute)
- [ ] Media edge cases (corrupted files, oversized)

