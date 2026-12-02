using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Models.Payloads;

namespace vectorapp.ServiceBusWorker.Handlers;

/// <summary>
/// Handles inbound text messages arriving from the Service Bus inbound-texts topic.
/// Resolves/creates Contact + ContactInformation, writes TextMessages, then publishes a domain event.
/// </summary>
public class InboundTextHandler
{
    private readonly string _connectionString;
    private readonly ServiceBusClient _serviceBusClient;
    private readonly ServiceBusOptions _serviceBusOptions;
    private readonly ILogger<InboundTextHandler> _logger;

    public InboundTextHandler(
        IConfiguration configuration,
        ServiceBusClient serviceBusClient,
        IOptions<ServiceBusOptions> serviceBusOptions,
        ILogger<InboundTextHandler> logger)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        _serviceBusClient = serviceBusClient;
        _serviceBusOptions = serviceBusOptions.Value;
        _logger = logger;
    }

    public async Task HandleAsync(
        InboundTextPayload payload,
        Guid correlationId,
        int? tenantId,
        Guid? connectionId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var normalizedFrom = NormalizePhone(payload.From);
        var processedMessages = new List<ProcessedInboundText>();

        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(cancellationToken);

        try
        {
            var contactMatches = await ResolveOrCreateContactsAsync(
                conn, tx, payload.From, normalizedFrom, tenantId, now);

            var uniqueMatches = contactMatches
                .GroupBy(m => new { m.ContactId, m.ContactInformationId })
                .Select(g => g.First())
                .ToList();

            foreach (var match in uniqueMatches)
            {
                var communicationThreadId = await ResolveOrCreateThreadAsync(
                    conn,
                    tx,
                    tenantId,
                    normalizedFrom,
                    match.ContactId,
                    match.ContactInformationId,
                    now);

                var textMessageId = await InsertTextMessageAsync(
                    conn,
                    tx,
                    payload,
                    correlationId,
                    tenantId,
                    match.ContactId,
                    match.ContactInformationId,
                    communicationThreadId,
                    now);

                processedMessages.Add(new ProcessedInboundText
                {
                    TextMessageId = textMessageId,
                    ContactId = match.ContactId,
                    CommunicationThreadId = communicationThreadId
                });
            }

            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }

        if (processedMessages.Count == 0)
        {
            throw new InvalidOperationException("Inbound text processing produced no contact targets.");
        }

        foreach (var processedMessage in processedMessages)
        {
            await PublishDomainEventAsync(
                processedMessage.TextMessageId,
                correlationId,
                tenantId,
                processedMessage.ContactId,
                processedMessage.CommunicationThreadId,
                connectionId,
                payload,
                cancellationToken);
        }

        var primaryMessage = processedMessages[0];

        _logger.LogInformation(
            "Inbound text processed. MatchedContactsCount={MatchedContactsCount} PublishedEventsCount={PublishedEventsCount} PrimaryTextMessageId={TextMessageId} PrimaryContactId={ContactId} PrimaryThreadId={ThreadId}",
            processedMessages.Count,
            processedMessages.Count,
            primaryMessage.TextMessageId,
            primaryMessage.ContactId,
            primaryMessage.CommunicationThreadId);
    }

    private async Task<IReadOnlyList<ContactLookup>> ResolveOrCreateContactsAsync(
        SqlConnection conn,
        SqlTransaction tx,
        string rawFrom,
        string normalizedFrom,
        int? tenantId,
        DateTime now)
    {
        var existing = (await conn.QueryAsync<ContactLookup>(@"
            SELECT
                ci.[Id] AS ContactInformationId,
                ci.[ContactId] AS ContactId
            FROM [ContactInformations] ci
            WHERE ci.[IsDeleted] = 0
              AND ci.[ContactId] IS NOT NULL
              AND (@TenantId IS NULL OR ci.[TenantId] = @TenantId)
              AND (ci.[NormalizedValue] = @Normalized OR ci.[Value] = @Raw)
            ORDER BY ci.[IsPrimary] DESC, ci.[CreationTime] DESC",
            new { TenantId = tenantId, Normalized = normalizedFrom, Raw = rawFrom },
            tx)).ToList();

        if (existing.Count > 0)
        {
            return existing;
        }

        var orphanContactInformationId = await conn.QueryFirstOrDefaultAsync<Guid?>(@"
            SELECT TOP 1 ci.[Id]
            FROM [ContactInformations] ci
            WHERE ci.[IsDeleted] = 0
              AND ci.[ContactId] IS NULL
              AND (@TenantId IS NULL OR ci.[TenantId] = @TenantId)
              AND (ci.[NormalizedValue] = @Normalized OR ci.[Value] = @Raw)
            ORDER BY ci.[IsPrimary] DESC, ci.[CreationTime] DESC",
            new { TenantId = tenantId, Normalized = normalizedFrom, Raw = rawFrom },
            tx);

        var contactId = Guid.NewGuid();
        var contactInformationId = orphanContactInformationId ?? Guid.NewGuid();

        await conn.ExecuteAsync(@"
            INSERT INTO [Contacts]
            (
                [Id],[TenantId],[FirstName],[LastName],[IsProvisional],[Source],[ProvisionDate],
                [Commercial],[DoNotSellPersonalInfo],[DoNotCall],[DoNotText],[DoNotMail],[DoNotEmail],[DoNotSellToCustomer],[Flagged],
                [CreationTime],[IsDeleted]
            )
            VALUES
            (
                @Id,@TenantId,@FirstName,@LastName,@IsProvisional,@Source,@ProvisionDate,
                @Commercial,@DoNotSellPersonalInfo,@DoNotCall,@DoNotText,@DoNotMail,@DoNotEmail,@DoNotSellToCustomer,@Flagged,
                @CreationTime,@IsDeleted
            )",
            new
            {
                Id = contactId,
                TenantId = tenantId,
                FirstName = "Unknown",
                LastName = "Inbound Text",
                IsProvisional = true,
                Source = "InboundText",
                ProvisionDate = now,
                Commercial = false,
                DoNotSellPersonalInfo = false,
                DoNotCall = false,
                DoNotText = false,
                DoNotMail = false,
                DoNotEmail = false,
                DoNotSellToCustomer = false,
                Flagged = false,
                CreationTime = now,
                IsDeleted = false
            },
            tx);

        if (orphanContactInformationId.HasValue)
        {
            await conn.ExecuteAsync(@"
                UPDATE [ContactInformations]
                SET [ContactId] = @ContactId
                WHERE [Id] = @ContactInformationId",
                new { ContactId = contactId, ContactInformationId = contactInformationId },
                tx);

            return
            [
                new ContactLookup
                {
                    ContactId = contactId,
                    ContactInformationId = contactInformationId
                }
            ];
        }

        await conn.ExecuteAsync(@"
            INSERT INTO [ContactInformations]
            (
                [Id],[TenantId],[Type],[Value],[Label],[IsActive],[IsPrimary],
                [VerificationDtm],[VerificationStatus],[VerificationSource],
                [OptedOut],[OptedOutDtm],[OptedOutNotes],
                [ContactId],[CreationTime],[IsDeleted]
            )
            VALUES
            (
                @Id,@TenantId,@Type,@Value,@Label,@IsActive,@IsPrimary,
                @VerificationDtm,@VerificationStatus,@VerificationSource,
                @OptedOut,@OptedOutDtm,@OptedOutNotes,
                @ContactId,@CreationTime,@IsDeleted
            )",
            new
            {
                Id = contactInformationId,
                TenantId = tenantId,
                Type = "Phone",
                Value = rawFrom,
                Label = "Mobile",
                IsActive = true,
                IsPrimary = true,
                VerificationDtm = now,
                VerificationStatus = "Unverified",
                VerificationSource = "InboundText",
                OptedOut = false,
                OptedOutDtm = now,
                OptedOutNotes = (string?)null,
                ContactId = contactId,
                CreationTime = now,
                IsDeleted = false
            },
            tx);

        return
        [
            new ContactLookup
            {
                ContactId = contactId,
                ContactInformationId = contactInformationId
            }
        ];
    }

    private async Task<Guid> ResolveOrCreateThreadAsync(
        SqlConnection conn,
        SqlTransaction tx,
        int? tenantId,
        string normalizedFrom,
        Guid contactId,
        Guid contactInformationId,
        DateTime now)
    {
        var thread = await conn.QueryFirstOrDefaultAsync<Guid?>(@"
            SELECT TOP 1 [Id]
            FROM [CommunicationThreads]
            WHERE [IsDeleted] = 0
              AND (@TenantId IS NULL OR [TenantId] = @TenantId)
              AND ([ContactInformationId] = @ContactInformationId OR [ContactId] = @ContactId)
            ORDER BY [LastMessageDtm] DESC",
            new
            {
                TenantId = tenantId,
                ContactId = contactId,
                ContactInformationId = contactInformationId
            },
            tx);

        if (thread.HasValue)
        {
            await conn.ExecuteAsync(@"
                UPDATE [CommunicationThreads]
                SET [LastMessageDtm] = @LastMessageDtm,
                    [ContactId] = @ContactId,
                    [ContactInformationId] = @ContactInformationId,
                    [ContactPhoneNumber] = @ContactPhoneNumber
                WHERE [Id] = @Id",
                new
                {
                    Id = thread.Value,
                    LastMessageDtm = now,
                    ContactId = contactId,
                    ContactInformationId = contactInformationId,
                    ContactPhoneNumber = normalizedFrom
                },
                tx);

            return thread.Value;
        }

        var threadId = Guid.NewGuid();

        await conn.ExecuteAsync(@"
            INSERT INTO [CommunicationThreads]
            (
                [Id],[TenantId],[ContactPhoneNumber],[LastMessageDtm],
                [ContactId],[ContactInformationId],[CreationTime],[IsDeleted]
            )
            VALUES
            (
                @Id,@TenantId,@ContactPhoneNumber,@LastMessageDtm,
                @ContactId,@ContactInformationId,@CreationTime,@IsDeleted
            )",
            new
            {
                Id = threadId,
                TenantId = tenantId,
                ContactPhoneNumber = normalizedFrom,
                LastMessageDtm = now,
                ContactId = contactId,
                ContactInformationId = contactInformationId,
                CreationTime = now,
                IsDeleted = false
            },
            tx);

        return threadId;
    }

    private async Task<Guid> InsertTextMessageAsync(
        SqlConnection conn,
        SqlTransaction tx,
        InboundTextPayload payload,
        Guid correlationId,
        int? tenantId,
        Guid contactId,
        Guid contactInformationId,
        Guid communicationThreadId,
        DateTime now)
    {
        var messageId = Guid.NewGuid();
        var media = ExtractInboundMedia(payload.RawFields);
        var numMedia = media.Count > 0 ? media.Count : (TryGetInt(payload.RawFields, "NumMedia") ?? 0);
        var accountSid = TryGetString(payload.RawFields, "AccountSid");
        var messagingServiceSid = TryGetString(payload.RawFields, "MessagingServiceSid");
        var priceUnit = TryGetString(payload.RawFields, "PriceUnit");
        var mediaUrls = media
            .Select(m => Truncate(m.Url, 1024))
            .Concat(Enumerable.Repeat<string?>(null, 10))
            .Take(10)
            .ToArray();

        await conn.ExecuteAsync(@"
            INSERT INTO [TextMessages]
            (
                [Id],[TenantId],[ContactId],[AuthorType],[Purpose],[ClientRequestId],[DispatchStatus],
                [ScheduleForDtm],[OccurredAtDtm],[DeliveredAtDtm],[AttachmentsJson],
                [DispatchError],[Sid],[AccountSid],[MessagingServiceSid],
                [FromNumber],[ToNumber],[Body],[Direction],[Status],
                [NumSegments],[NumMedia],[SentDtm],[ErrorCode],[ErrorMessage],
                [Price],[PriceUnit],[CommunicationThreadId],
                [Media1],[Media2],[Media3],[Media4],[Media5],[Media6],[Media7],[Media8],[Media9],[Media10],
                [CreationTime]
            )
            VALUES
            (
                @Id,@TenantId,@ContactId,@AuthorType,@Purpose,@ClientRequestId,@DispatchStatus,
                @ScheduleForDtm,@OccurredAtDtm,@DeliveredAtDtm,@AttachmentsJson,
                @DispatchError,@Sid,@AccountSid,@MessagingServiceSid,
                @FromNumber,@ToNumber,@Body,@Direction,@Status,
                @NumSegments,@NumMedia,@SentDtm,@ErrorCode,@ErrorMessage,
                @Price,@PriceUnit,@CommunicationThreadId,
                @Media1,@Media2,@Media3,@Media4,@Media5,@Media6,@Media7,@Media8,@Media9,@Media10,
                @CreationTime
            )",
            new
            {
                Id = messageId,
                TenantId = tenantId,
                ContactId = contactId,
                AuthorType = "Contact",
                Purpose = "Inbound",
                ClientRequestId = correlationId,
                DispatchStatus = "Received",
                ScheduleForDtm = now,
                OccurredAtDtm = now,
                DeliveredAtDtm = now,
                AttachmentsJson = JsonSerializer.Serialize(media),
                DispatchError = (string?)null,
                Sid = payload.ProviderMessageSid,
                AccountSid = accountSid,
                MessagingServiceSid = messagingServiceSid,
                FromNumber = payload.From,
                ToNumber = payload.To,
                Body = payload.Body,
                Direction = "Inbound",
                Status = "Received",
                NumSegments = CalculateSegments(payload.Body),
                NumMedia = numMedia,
                SentDtm = now,
                ErrorCode = 0,
                ErrorMessage = (string?)null,
                Price = 0m,
                PriceUnit = priceUnit,
                CommunicationThreadId = communicationThreadId,
                Media1 = mediaUrls[0],
                Media2 = mediaUrls[1],
                Media3 = mediaUrls[2],
                Media4 = mediaUrls[3],
                Media5 = mediaUrls[4],
                Media6 = mediaUrls[5],
                Media7 = mediaUrls[6],
                Media8 = mediaUrls[7],
                Media9 = mediaUrls[8],
                Media10 = mediaUrls[9],
                CreationTime = now
            },
            tx);

        return messageId;
    }

    private async Task PublishDomainEventAsync(
        Guid textMessageId,
        Guid correlationId,
        int? tenantId,
        Guid contactId,
        Guid communicationThreadId,
        Guid? connectionId,
        InboundTextPayload payload,
        CancellationToken cancellationToken)
    {
        try
        {
            var domainEvent = new DomainEventPayload
            {
                EventType = "InboundTextReceived",
                EntityType = "TextMessage",
                EntityId = textMessageId,
                TenantId = tenantId,
                ContactId = contactId,
                ThreadId = communicationThreadId,
                OccurredAt = DateTime.UtcNow
            };

            var sender = _serviceBusClient.CreateSender(_serviceBusOptions.Topics.DomainEvents);
            var sbMessage = new ServiceBusMessage(JsonSerializer.Serialize(domainEvent))
            {
                CorrelationId = correlationId.ToString(),
                Subject = domainEvent.EventType,
                ApplicationProperties =
                {
                    ["TenantId"] = tenantId?.ToString(),
                    ["EntityId"] = textMessageId.ToString(),
                    ["ConnectionId"] = connectionId?.ToString() ?? string.Empty,
                    ["From"] = payload.From,
                    ["To"] = payload.To
                }
            };

            await sender.SendMessageAsync(sbMessage, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish domain event for TextMessageId={TextMessageId}", textMessageId);
        }
    }

    private static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        var trimmed = phone.Trim();
        var isPlus = trimmed.StartsWith('+');
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        return isPlus ? $"+{digits}" : digits;
    }

    private static int CalculateSegments(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return 1;

        return (int)Math.Ceiling(body.Length / 160d);
    }

    private static int? TryGetInt(Dictionary<string, string> fields, string key)
    {
        return fields.TryGetValue(key, out var value) && int.TryParse(value, out var parsed)
            ? parsed
            : null;
    }

    private static string? TryGetString(Dictionary<string, string> fields, string key)
    {
        return fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
    }

    private static List<InboundMediaAttachment> ExtractInboundMedia(Dictionary<string, string> fields)
    {
        var media = new List<InboundMediaAttachment>(10);

        for (var index = 0; index < 10; index++)
        {
            var url = TryGetString(fields, $"MediaUrl{index}");
            if (string.IsNullOrWhiteSpace(url))
                continue;

            media.Add(new InboundMediaAttachment
            {
                Url = url,
                ContentType = TryGetString(fields, $"MediaContentType{index}")
            });
        }

        return media;
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            return value;

        return value[..maxLength];
    }

    private sealed class ContactLookup
    {
        public Guid ContactInformationId { get; set; }
        public Guid ContactId { get; set; }
    }

    private sealed class ProcessedInboundText
    {
        public Guid TextMessageId { get; set; }
        public Guid ContactId { get; set; }
        public Guid CommunicationThreadId { get; set; }
    }

    private sealed class InboundMediaAttachment
    {
        public string Url { get; set; } = string.Empty;
        public string? ContentType { get; set; }
    }
}
