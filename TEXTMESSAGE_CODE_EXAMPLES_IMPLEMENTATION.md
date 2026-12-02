# Code Examples: Batch Processing & Media Support

## ?? APPSERVICE: SEND TEXT MESSAGE WITH MEDIA

```csharp
// File: src/vectorapp.Application/TextMessaging/TextMessagesAppService.cs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Runtime.Session;
using vectorapp.TextMessaging.Entities;
using vectorapp.TextMessaging.Dtos;
using vectorapp.TextMessaging.Services;
using Microsoft.EntityFrameworkCore;

namespace vectorapp.TextMessaging.Services;

public interface ITextMessagesAppService : IApplicationService
{
    Task<TextMessageDto> SendTextMessageAsync(SendTextMessageDto input);
    Task<TextMessageDto> GetTextMessageAsync(Guid messageId);
    Task<List<TextMessageDto>> GetConversationAsync(Guid threadId);
}

[UnitOfWork]
public class TextMessagesAppService : ApplicationService, ITextMessagesAppService
{
    private readonly IRepository<TextMessage, Guid> _messageRepository;
    private readonly IRepository<MessageMedia, Guid> _mediaRepository;
    private readonly IRepository<TextMessageOutboxRealtime, Guid> _realtimeRepository;
    private readonly IRepository<TextMessageOutboxBatched, Guid> _batchedRepository;
    
    private readonly ITextMessageConfigService _configService;
    private readonly IMediaStorageService _mediaStorageService;
    private readonly ITextMessagePublisher _publisher;

    public TextMessagesAppService(
        IRepository<TextMessage, Guid> messageRepository,
        IRepository<MessageMedia, Guid> mediaRepository,
        IRepository<TextMessageOutboxRealtime, Guid> realtimeRepository,
        IRepository<TextMessageOutboxBatched, Guid> batchedRepository,
        ITextMessageConfigService configService,
        IMediaStorageService mediaStorageService,
        ITextMessagePublisher publisher)
    {
        _messageRepository = messageRepository;
        _mediaRepository = mediaRepository;
        _realtimeRepository = realtimeRepository;
        _batchedRepository = batchedRepository;
        _configService = configService;
        _mediaStorageService = mediaStorageService;
        _publisher = publisher;
    }

    /// <summary>
    /// Send a text message (SMS/MMS) with optional media
    /// 
    /// Flow:
    /// 1. Validate input
    /// 2. Process media files (validate, determine storage)
    /// 3. Create TextMessage entity with embedded media
    /// 4. Get tenant's sending strategy
    /// 5. Queue to appropriate outbox (realtime/batch)
    /// 6. Return confirmation
    /// </summary>
    public async Task<TextMessageDto> SendTextMessageAsync(SendTextMessageDto input)
    {
        try
        {
            // 1. VALIDATE INPUT
            ValidateSendRequest(input);

            var tenantId = AbpSession.TenantId;
            Logger.Info($"Processing text message send request for tenant {tenantId}");

            // 2. PROCESS MEDIA
            Logger.Info($"Processing {input.MediaFiles?.Count ?? 0} media files");
            var mediaFiles = new List<MessageMedia>();
            
            if (input.MediaFiles != null && input.MediaFiles.Any())
            {
                mediaFiles = await _mediaStorageService.ProcessMediaFilesAsync(
                    input.MediaFiles,
                    tenantId);
            }

            // 3. CREATE TEXT MESSAGE (main entity for conversation)
            var textMessage = new TextMessage
            {
                PhoneNumber = input.RecipientPhoneNumber,
                MessageBody = input.MessageBody,
                MessageType = "Outbound",
                Status = "Pending",
                ConversationThreadId = input.ConversationThreadId,
                TenantId = tenantId,
                MediaFiles = mediaFiles,
                CreationTime = DateTime.UtcNow
            };

            Logger.Info($"Created TextMessage {textMessage.Id} with {mediaFiles.Count} media files");

            // Save main message
            await _messageRepository.InsertAsync(textMessage);
            await CurrentUnitOfWork.SaveChangesAsync();

            // 4. GET TENANT STRATEGY
            var tenantConfig = await _configService.GetTenantConfigAsync(tenantId.GetValueOrDefault());
            var strategy = input.SendingStrategyOverride ?? tenantConfig.SendingStrategy;

            Logger.Info($"Using sending strategy: {strategy}");

            // 5. QUEUE BASED ON STRATEGY
            switch (strategy)
            {
                case "realtime":
                    await QueueForRealtimeSendingAsync(textMessage, mediaFiles, tenantId);
                    break;

                case "batched":
                    await QueueForBatchedSendingAsync(textMessage, mediaFiles, tenantId);
                    break;

                case "hybrid":
                    await QueueForHybridSendingAsync(textMessage, mediaFiles, tenantId, tenantConfig);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown strategy: {strategy}");
            }

            await CurrentUnitOfWork.SaveChangesAsync();

            Logger.Info($"TextMessage {textMessage.Id} queued successfully");

            // 6. RETURN RESULT
            return MapToDto(textMessage);
        }
        catch (Exception ex)
        {
            Logger.Error($"Error sending text message: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Queue message for REALTIME sending (within 10 seconds)
    /// 
    /// Strategy:
    /// - Immediate processing
    /// - Per-message retry (exponential backoff)
    /// - Max 100 per tenant per job
    /// - Use for: alerts, OTPs, time-sensitive
    /// </summary>
    private async Task QueueForRealtimeSendingAsync(
        TextMessage message,
        List<MessageMedia> mediaFiles,
        int? tenantId)
    {
        Logger.Info($"Queueing to realtime for tenant {tenantId}");

        // Serialize media files to JSON
        var mediaJson = SerializeMediaFiles(mediaFiles);

        var queueEntry = new TextMessageOutboxRealtime
        {
            TenantId = tenantId,
            PhoneNumber = message.PhoneNumber,
            MessageBody = message.MessageBody,
            MediaFilesJson = mediaJson,
            Status = "Pending",
            RetryCount = 0,
            MaxRetries = 5,
            Priority = 10,  // Standard priority
            NextRetryTime = DateTime.UtcNow,  // Process immediately in next job run
            ConversationThreadId = message.ConversationThreadId,
            MainTextMessageId = message.Id,
            CreationTime = DateTime.UtcNow
        };

        await _realtimeRepository.InsertAsync(queueEntry);
        Logger.Info($"Added to realtime queue: {queueEntry.Id}");
    }

    /// <summary>
    /// Queue message for BATCHED sending (within 5 minutes)
    /// 
    /// Strategy:
    /// - Group messages by BatchId
    /// - Batch-level retry (all retry together)
    /// - Max 100 messages per batch
    /// - Use for: marketing, standard notifications
    /// </summary>
    private async Task QueueForBatchedSendingAsync(
        TextMessage message,
        List<MessageMedia> mediaFiles,
        int? tenantId)
    {
        Logger.Info($"Queueing to batched for tenant {tenantId}");

        // Get or create batch for this tenant
        // Batch window: 5 minutes
        var batchWindow = DateTime.UtcNow.AddMinutes(5);
        var batchId = Guid.NewGuid();  // New batch

        // Note: In real implementation, you might try to add to existing batch
        // if it's not full yet (< 100 messages)
        
        var mediaJson = SerializeMediaFiles(mediaFiles);

        var queueEntry = new TextMessageOutboxBatched
        {
            BatchId = batchId,
            TenantId = tenantId,
            PhoneNumber = message.PhoneNumber,
            MessageBody = message.MessageBody,
            MediaFilesJson = mediaJson,
            Status = "Pending",
            BatchStatus = "Pending",
            MessagesInBatch = 1,  // Start with 1 (will be counted in batch)
            RetryCount = 0,
            MaxRetries = 3,  // Fewer retries for batch
            NextRetryTime = batchWindow,  // Wait for batch window
            BatchCreatedTime = DateTime.UtcNow,
            ConversationThreadId = message.ConversationThreadId,
            MainTextMessageId = message.Id,
            CreationTime = DateTime.UtcNow
        };

        await _batchedRepository.InsertAsync(queueEntry);
        Logger.Info($"Added to batched queue: BatchId={batchId}, Entry={queueEntry.Id}");
    }

    /// <summary>
    /// Queue message for HYBRID sending (mix of realtime and batched)
    /// 
    /// Strategy:
    /// - First N messages (e.g., 100/hour) sent realtime
    /// - Excess sent batched
    /// - Use for: budget-aware tenants with peak needs
    /// </summary>
    private async Task QueueForHybridSendingAsync(
        TextMessage message,
        List<MessageMedia> mediaFiles,
        int? tenantId,
        TextMessageTenantConfig config)
    {
        Logger.Info($"Queueing to hybrid for tenant {tenantId}");

        // Check how many realtime messages sent in last hour
        var oneHourAgo = DateTime.UtcNow.AddHours(-1);
        var realtimeCountLastHour = await _realtimeRepository
            .GetAll()
            .Where(m => m.TenantId == tenantId &&
                        m.CreationTime >= oneHourAgo &&
                        m.Status == "Sent")
            .CountAsync();

        var limit = config.RealtimeLimitPerHour ?? 100;

        if (realtimeCountLastHour < limit)
        {
            // Still under limit, send realtime
            Logger.Info($"Hybrid: Under realtime limit ({realtimeCountLastHour}/{limit}), using realtime");
            await QueueForRealtimeSendingAsync(message, mediaFiles, tenantId);
        }
        else
        {
            // Over limit, batch it
            Logger.Info($"Hybrid: Over realtime limit ({realtimeCountLastHour}/{limit}), using batch");
            await QueueForBatchedSendingAsync(message, mediaFiles, tenantId);
        }
    }

    /// <summary>
    /// Get a single text message with all its media
    /// </summary>
    public async Task<TextMessageDto> GetTextMessageAsync(Guid messageId)
    {
        var message = await _messageRepository
            .GetAll()
            .Include(m => m.MediaFiles)
            .FirstOrDefaultAsync(m => m.Id == messageId);

        if (message == null)
            throw new InvalidOperationException($"Message {messageId} not found");

        return MapToDto(message);
    }

    /// <summary>
    /// Get all messages in a conversation thread
    /// </summary>
    public async Task<List<TextMessageDto>> GetConversationAsync(Guid threadId)
    {
        var messages = await _messageRepository
            .GetAll()
            .Include(m => m.MediaFiles)
            .Where(m => m.ConversationThreadId == threadId)
            .OrderByDescending(m => m.CreationTime)
            .ToListAsync();

        return messages.Select(MapToDto).ToList();
    }

    // HELPER METHODS

    private void ValidateSendRequest(SendTextMessageDto input)
    {
        if (string.IsNullOrEmpty(input.RecipientPhoneNumber))
            throw new InvalidOperationException("Phone number is required");

        if (string.IsNullOrEmpty(input.MessageBody))
            throw new InvalidOperationException("Message body is required");

        if (input.MessageBody.Length > 4096)
            throw new InvalidOperationException("Message too long (max 4096 chars)");

        // Validate E.164 format
        if (!input.RecipientPhoneNumber.StartsWith("+"))
            throw new InvalidOperationException("Phone number must be in E.164 format (+1-555-0123)");
    }

    private string SerializeMediaFiles(List<MessageMedia> mediaFiles)
    {
        if (!mediaFiles.Any())
            return null;

        var serialized = JsonConvert.SerializeObject(mediaFiles.Select(m => new
        {
            m.Id,
            m.FileName,
            m.ContentType,
            m.BinaryData,
            m.StorageUrl,
            m.FileSizeBytes,
            m.ImageWidth,
            m.ImageHeight,
            m.TwilioMediaSid,
            m.UploadStatus
        }).ToList());

        return serialized;
    }

    private TextMessageDto MapToDto(TextMessage message)
    {
        return new TextMessageDto
        {
            Id = message.Id,
            PhoneNumber = message.PhoneNumber,
            MessageBody = message.MessageBody,
            MediaFiles = message.MediaFiles?.Select(m => new MessageMediaDto
            {
                Id = m.Id,
                FileName = m.FileName,
                ContentType = m.ContentType,
                FileSizeBytes = m.FileSizeBytes,
                ImageWidth = m.ImageWidth,
                ImageHeight = m.ImageHeight,
                DurationSeconds = m.DurationSeconds,
                UploadStatus = m.UploadStatus,
                DeliveryStatus = m.DeliveryStatus,
                TwilioMediaSid = m.TwilioMediaSid,
                TwilioMediaUrl = m.TwilioMediaUrl,
                UploadedTime = m.UploadedTime,
                ErrorMessage = m.ErrorMessage
            }).ToList() ?? new List<MessageMediaDto>(),
            MessageType = message.MessageType,
            Status = message.Status,
            ConversationThreadId = message.ConversationThreadId,
            CreationTime = message.CreationTime,
            SentTime = message.SentTime,
            DeliveredTime = message.DeliveredTime,
            ErrorMessage = message.ErrorMessage,
            TwilioMessageSid = message.TwilioMessageSid
        };
    }
}
```

---

## ?? REALTIME BACKGROUND JOB

```csharp
// File: src/vectorapp.Application/TextMessaging/Jobs/ProcessRealtimeSenderJob.cs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Hangfire;
using vectorapp.TextMessaging.Entities;
using vectorapp.TextMessaging.Services;

namespace vectorapp.TextMessaging.Jobs;

/// <summary>
/// Background job for realtime text message sending
/// 
/// Schedule: Every 10 seconds
/// Strategy: Per-tenant fairness (max 100 messages per tenant per job)
/// Retry: Exponential backoff per message
/// 
/// This job ensures that no tenant can monopolize the queue
/// </summary>
[DisallowConcurrentExecution]
public class ProcessRealtimeSenderJob
{
    private readonly IRepository<TextMessageOutboxRealtime, Guid> _realtimeRepository;
    private readonly ITextMessagePublisher _publisher;
    private readonly ILogger<ProcessRealtimeSenderJob> _logger;

    public ProcessRealtimeSenderJob(
        IRepository<TextMessageOutboxRealtime, Guid> realtimeRepository,
        ITextMessagePublisher publisher,
        ILogger<ProcessRealtimeSenderJob> logger)
    {
        _realtimeRepository = realtimeRepository;
        _publisher = publisher;
        _logger = logger;
    }

    /// <summary>
    /// Main job method - called by Hangfire every 10 seconds
    /// </summary>
    public async Task SendRealtimeMessagesAsync()
    {
        try
        {
            _logger.LogInformation("ProcessRealtimeSenderJob started");

            // Get all pending messages
            var pendingMessages = _realtimeRepository
                .GetAll()
                .Where(m => m.Status == "Pending" &&
                            m.NextRetryTime <= DateTime.UtcNow &&
                            !m.SkipTenantProcessing)
                .ToList();

            if (!pendingMessages.Any())
            {
                _logger.LogInformation("No pending messages to send");
                return;
            }

            _logger.LogInformation($"Found {pendingMessages.Count} pending messages");

            // GROUP BY TENANT FOR FAIR PROCESSING
            var tenantGroups = pendingMessages
                .GroupBy(m => m.TenantId)
                .ToDictionary(g => g.Key, g => g.ToList());

            _logger.LogInformation($"Processing {tenantGroups.Count} tenant groups");

            // Process each tenant's messages
            foreach (var (tenantId, messages) in tenantGroups)
            {
                try
                {
                    await ProcessTenantMessagesAsync(tenantId, messages);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        $"Error processing messages for tenant {tenantId}");
                    // Continue with next tenant
                }
            }

            _logger.LogInformation("ProcessRealtimeSenderJob completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ProcessRealtimeSenderJob");
            throw;
        }
    }

    /// <summary>
    /// Process messages for a single tenant (max 100 per job)
    /// </summary>
    private async Task ProcessTenantMessagesAsync(int? tenantId, List<TextMessageOutboxRealtime> messages)
    {
        _logger.LogInformation(
            $"Processing {messages.Count} messages for tenant {tenantId}");

        // Limit to 100 per tenant per job (fair share)
        var maxMessages = 100;
        var messagesToProcess = messages
            .OrderBy(m => m.Priority)
            .ThenBy(m => m.RetryCount)
            .Take(maxMessages)
            .ToList();

        _logger.LogInformation(
            $"Will process {messagesToProcess.Count} of {messages.Count} messages");

        foreach (var message in messagesToProcess)
        {
            try
            {
                await ProcessSingleMessageAsync(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    $"Error processing message {message.Id}");
                // Continue with next message
            }
        }
    }

    /// <summary>
    /// Process a single message:
    /// 1. Mark as sending
    /// 2. Deserialize media
    /// 3. Publish to ESB
    /// 4. On failure: set retry time with exponential backoff
    /// </summary>
    private async Task ProcessSingleMessageAsync(TextMessageOutboxRealtime message)
    {
        _logger.LogInformation($"Processing message {message.Id}");

        try
        {
            // 1. Mark as sending
            message.Status = "Sending";
            message.RetryCount++;

            await _realtimeRepository.UpdateAsync(message);

            // 2. Deserialize media
            var mediaFiles = DeserializeMediaFiles(message.MediaFilesJson);

            // 3. Publish to ESB
            var @event = new SendOutboundSmsRealtimeEvent
            {
                MessageId = message.Id,
                TenantId = message.TenantId,
                PhoneNumber = message.PhoneNumber,
                MessageBody = message.MessageBody,
                MediaFiles = mediaFiles,
                Priority = "high",
                MainTextMessageId = message.MainTextMessageId,
                ConversationThreadId = message.ConversationThreadId,
                Timestamp = DateTime.UtcNow
            };

            _logger.LogInformation($"Publishing event for message {message.Id}");
            await _publisher.PublishOutboundSmsRealtimeAsync(@event);

            // Success - will be marked as Sent when result comes back
            _logger.LogInformation($"Event published for message {message.Id}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing message {message.Id}");
            await HandleSendFailureAsync(message, ex);
        }
    }

    /// <summary>
    /// Handle send failure:
    /// - Calculate next retry time (exponential backoff)
    /// - Check if max retries exceeded
    /// - Update message status
    /// </summary>
    private async Task HandleSendFailureAsync(
        TextMessageOutboxRealtime message,
        Exception ex)
    {
        _logger.LogWarning(
            $"Message {message.Id} send failed (attempt {message.RetryCount}): {ex.Message}");

        if (message.RetryCount >= message.MaxRetries)
        {
            // Max retries exceeded
            message.Status = "Failed";
            message.ErrorMessage = $"Max retries exceeded: {ex.Message}";

            _logger.LogError(
                $"Message {message.Id} failed after {message.MaxRetries} retries");

            await _realtimeRepository.UpdateAsync(message);
            return;
        }

        // Calculate next retry time with exponential backoff
        // Backoff: 1, 2, 4, 8, 16 seconds
        var backoffSeconds = (int)Math.Pow(2, message.RetryCount - 1);
        message.NextRetryTime = DateTime.UtcNow.AddSeconds(backoffSeconds);
        message.Status = "Pending";
        message.ErrorMessage = ex.Message;

        _logger.LogInformation(
            $"Message {message.Id} will retry in {backoffSeconds} seconds");

        await _realtimeRepository.UpdateAsync(message);
    }

    /// <summary>
    /// Deserialize media JSON back to objects
    /// </summary>
    private List<MessageMediaInfo> DeserializeMediaFiles(string mediaJson)
    {
        if (string.IsNullOrEmpty(mediaJson))
            return new List<MessageMediaInfo>();

        return JsonConvert.DeserializeObject<List<MessageMediaInfo>>(mediaJson)
               ?? new List<MessageMediaInfo>();
    }
}

/// <summary>
/// Media file info for ESB event
/// </summary>
public class MessageMediaInfo
{
    public Guid Id { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public byte[] BinaryData { get; set; }
    public string StorageUrl { get; set; }
    public long FileSizeBytes { get; set; }
    public int? ImageWidth { get; set; }
    public int? ImageHeight { get; set; }
    public string TwilioMediaSid { get; set; }
    public string UploadStatus { get; set; }
}

/// <summary>
/// ESB event for realtime sending
/// </summary>
public class SendOutboundSmsRealtimeEvent
{
    public Guid MessageId { get; set; }
    public int? TenantId { get; set; }
    public string PhoneNumber { get; set; }
    public string MessageBody { get; set; }
    public List<MessageMediaInfo> MediaFiles { get; set; } = new();
    public string Priority { get; set; }
    public Guid? MainTextMessageId { get; set; }
    public Guid? ConversationThreadId { get; set; }
    public DateTime Timestamp { get; set; }
}
```

---

## ?? BATCH BACKGROUND JOB

```csharp
// File: src/vectorapp.Application/TextMessaging/Jobs/ProcessBatchSenderJob.cs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Hangfire;
using vectorapp.TextMessaging.Entities;
using vectorapp.TextMessaging.Services;

namespace vectorapp.TextMessaging.Jobs;

/// <summary>
/// Background job for batched text message sending
/// 
/// Schedule: Every 5 minutes
/// Strategy: Groups messages by BatchId (100 per batch = 1 ESB event)
/// Retry: Entire batch retries together
/// 
/// Efficiency: 100 SMS messages = 1 ESB event (vs 100 in realtime)
/// </summary>
[DisallowConcurrentExecution]
public class ProcessBatchSenderJob
{
    private readonly IRepository<TextMessageOutboxBatched, Guid> _batchedRepository;
    private readonly ITextMessagePublisher _publisher;
    private readonly ILogger<ProcessBatchSenderJob> _logger;

    public ProcessBatchSenderJob(
        IRepository<TextMessageOutboxBatched, Guid> batchedRepository,
        ITextMessagePublisher publisher,
        ILogger<ProcessBatchSenderJob> logger)
    {
        _batchedRepository = batchedRepository;
        _publisher = publisher;
        _logger = logger;
    }

    /// <summary>
    /// Main job method - called by Hangfire every 5 minutes
    /// </summary>
    public async Task SendBatchedMessagesAsync()
    {
        try
        {
            _logger.LogInformation("ProcessBatchSenderJob started");

            // Get all pending messages
            var pendingMessages = _batchedRepository
                .GetAll()
                .Where(m => m.Status == "Pending" &&
                            m.NextRetryTime <= DateTime.UtcNow)
                .ToList();

            if (!pendingMessages.Any())
            {
                _logger.LogInformation("No pending batch messages to send");
                return;
            }

            _logger.LogInformation($"Found {pendingMessages.Count} pending batch messages");

            // GROUP BY BATCH ID (all messages in same batch sent together)
            var batches = pendingMessages
                .GroupBy(m => m.BatchId)
                .ToDictionary(g => g.Key, g => g.ToList());

            _logger.LogInformation($"Processing {batches.Count} batches");

            // Process each batch
            foreach (var (batchId, messages) in batches)
            {
                try
                {
                    await ProcessBatchAsync(batchId, messages);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error processing batch {batchId}");
                    // Continue with next batch
                }
            }

            _logger.LogInformation("ProcessBatchSenderJob completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ProcessBatchSenderJob");
            throw;
        }
    }

    /// <summary>
    /// Process a single batch:
    /// 1. Deserialize all message media
    /// 2. Create batch event
    /// 3. Publish to ESB (1 event for 100 messages!)
    /// 4. Mark all messages as sending
    /// 5. On failure: set retry for entire batch
    /// </summary>
    private async Task ProcessBatchAsync(Guid batchId, List<TextMessageOutboxBatched> messages)
    {
        _logger.LogInformation($"Processing batch {batchId} with {messages.Count} messages");

        try
        {
            // 1. Extract batch info
            var firstMsg = messages.First();
            var tenantId = firstMsg.TenantId;
            var batchCreatedTime = firstMsg.BatchCreatedTime ?? DateTime.UtcNow;

            // 2. Deserialize all media files
            var batchMessages = messages.Select(m => new BatchedMessageInfo
            {
                MessageId = m.Id,
                PhoneNumber = m.PhoneNumber,
                MessageBody = m.MessageBody,
                MediaFiles = DeserializeMediaFiles(m.MediaFilesJson),
                MainTextMessageId = m.MainTextMessageId,
                ConversationThreadId = m.ConversationThreadId
            }).ToList();

            // 3. Create batch event
            var batchEvent = new SendOutboundSmsBatchedEvent
            {
                BatchId = batchId,
                TenantId = tenantId,
                Messages = batchMessages,
                MessageCount = messages.Count,
                CreatedTime = batchCreatedTime,
                Timestamp = DateTime.UtcNow
            };

            _logger.LogInformation($"Publishing batch event {batchId} with {messages.Count} messages");

            // 4. Publish to ESB (1 event for all messages!)
            await _publisher.PublishOutboundSmsBatchedAsync(batchEvent);

            // 5. Mark all messages as sending
            foreach (var msg in messages)
            {
                msg.Status = "Sending";
                msg.BatchStatus = "Sending";
                msg.RetryCount++;
                await _batchedRepository.UpdateAsync(msg);
            }

            _logger.LogInformation($"Batch {batchId} published, {messages.Count} messages marked as sending");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing batch {batchId}");
            await HandleBatchFailureAsync(messages, ex);
        }
    }

    /// <summary>
    /// Handle batch failure:
    /// - All messages in batch are affected
    /// - Calculate next retry time for entire batch
    /// - Check if max retries exceeded
    /// </summary>
    private async Task HandleBatchFailureAsync(
        List<TextMessageOutboxBatched> messages,
        Exception ex)
    {
        _logger.LogWarning(
            $"Batch send failed: {ex.Message}");

        var firstMsg = messages.First();
        if (firstMsg.RetryCount >= firstMsg.MaxRetries)
        {
            // Max retries exceeded for entire batch
            _logger.LogError(
                $"Batch {firstMsg.BatchId} failed after {firstMsg.MaxRetries} retries");

            foreach (var msg in messages)
            {
                msg.Status = "Failed";
                msg.BatchStatus = "Failed";
                msg.ErrorMessage = $"Batch failed after {msg.MaxRetries} retries: {ex.Message}";
                await _batchedRepository.UpdateAsync(msg);
            }

            return;
        }

        // Calculate next retry time (exponential backoff)
        // For batch: 1, 2, 4 minutes (fewer retries than individual)
        var backoffMinutes = (int)Math.Pow(2, firstMsg.RetryCount - 1);
        var nextRetryTime = DateTime.UtcNow.AddMinutes(backoffMinutes);

        _logger.LogInformation(
            $"Batch {firstMsg.BatchId} will retry in {backoffMinutes} minutes");

        // Update all messages in batch with same retry time
        foreach (var msg in messages)
        {
            msg.Status = "Pending";
            msg.BatchStatus = "Pending";
            msg.NextRetryTime = nextRetryTime;
            msg.ErrorMessage = ex.Message;
            await _batchedRepository.UpdateAsync(msg);
        }
    }

    private List<MessageMediaInfo> DeserializeMediaFiles(string mediaJson)
    {
        if (string.IsNullOrEmpty(mediaJson))
            return new List<MessageMediaInfo>();

        return JsonConvert.DeserializeObject<List<MessageMediaInfo>>(mediaJson)
               ?? new List<MessageMediaInfo>();
    }
}

/// <summary>
/// Single message info within a batch
/// </summary>
public class BatchedMessageInfo
{
    public Guid MessageId { get; set; }
    public string PhoneNumber { get; set; }
    public string MessageBody { get; set; }
    public List<MessageMediaInfo> MediaFiles { get; set; } = new();
    public Guid? MainTextMessageId { get; set; }
    public Guid? ConversationThreadId { get; set; }
}

/// <summary>
/// ESB event for batched sending (1 event for 100 messages!)
/// </summary>
public class SendOutboundSmsBatchedEvent
{
    public Guid BatchId { get; set; }
    public int? TenantId { get; set; }
    public List<BatchedMessageInfo> Messages { get; set; } = new();
    public int MessageCount { get; set; }
    public DateTime CreatedTime { get; set; }
    public DateTime Timestamp { get; set; }
}
```

---

## ?? HANGFIRE JOB REGISTRATION

```csharp
// File: src/vectorapp.Web.Core/BackgroundJobs/TextMessageJobRegistration.cs

using Hangfire;
using vectorapp.TextMessaging.Jobs;

namespace vectorapp.Web.Core.BackgroundJobs;

public static class TextMessageJobRegistration
{
    public static void RegisterTextMessageJobs()
    {
        // Realtime job: Every 10 seconds
        // Ensures realtime messages sent quickly (within 10 seconds)
        RecurringJob.AddOrUpdate<ProcessRealtimeSenderJob>(
            "send-realtime-text-messages",
            job => job.SendRealtimeMessagesAsync(),
            Cron.SecondInterval(10),
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc }
        );

        // Batch job: Every 5 minutes
        // Efficient batch sending (100 messages = 1 ESB event)
        RecurringJob.AddOrUpdate<ProcessBatchSenderJob>(
            "send-batched-text-messages",
            job => job.SendBatchedMessagesAsync(),
            Cron.MinuteInterval(5),
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc }
        );
    }
}
```

Register in Startup.cs:

```csharp
// In vectorappWebCoreModule.cs or Startup.cs

public override void PostInitialize()
{
    base.PostInitialize();
    
    // Register text message jobs
    TextMessageJobRegistration.RegisterTextMessageJobs();
}
```

---

## ?? CONFIGURATION EXAMPLE

```csharp
// File: src/vectorapp.Core.Shared/TextMessaging/TextMessageTenantConfig.cs

public class TextMessageTenantConfig
{
    public int TenantId { get; set; }
    
    /// <summary>
    /// Sending strategy: "realtime" | "batched" | "hybrid"
    /// </summary>
    public string SendingStrategy { get; set; } = "batched";
    
    /// <summary>
    /// For hybrid: Max realtime messages per hour
    /// </summary>
    public int RealtimeLimitPerHour { get; set; } = 100;
    
    /// <summary>
    /// Media storage: "database" | "blob" | "auto"
    /// </summary>
    public string MediaStorageType { get; set; } = "auto";
    
    /// <summary>
    /// Max media file size (bytes)
    /// </summary>
    public int MaxMediaSizeBytes { get; set; } = 5_000_000;
    
    /// <summary>
    /// Batching config
    /// </summary>
    public int MaxMessagesPerBatch { get; set; } = 100;
    public int BatchWindowMinutes { get; set; } = 5;
    
    /// <summary>
    /// Retry config
    /// </summary>
    public int MaxRetries { get; set; } = 5;
    public int RetryBackoffSeconds { get; set; } = 2;
}
```

