using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using vectorapp.ServiceBusWorker.Models;

namespace vectorapp.ServiceBusWorker.Handlers;

public class TextMessageHandler
{
    private readonly string _connectionString;
    private readonly ILogger<TextMessageHandler> _logger;

    public TextMessageHandler(IConfiguration configuration, ILogger<TextMessageHandler> logger)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        _logger = logger;
    }

    public async Task<HandleResult> HandleAsync(TextMessageOutbox message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message.ToNumber))
            return HandleResult.Fail("TextMessageOutbox is missing 'To'.");

        if (string.IsNullOrWhiteSpace(message.Message))
            return HandleResult.Fail("TextMessageOutbox is missing 'Body'.");

        if (string.IsNullOrWhiteSpace(message.AccountSid) || string.IsNullOrWhiteSpace(message.AuthToken))
            return HandleResult.Fail($"No Twilio credentials on ConnectionId={message.ConnectionId}.");

        try
        {
            TwilioClient.Init(message.AccountSid, message.AuthToken);

            var result = await MessageResource.CreateAsync(
                to: new Twilio.Types.PhoneNumber(message.ToNumber),
                from: string.IsNullOrWhiteSpace(message.MessagingServiceSid)
                    ? new Twilio.Types.PhoneNumber(message.FromPhoneNumber)
                    : null,
                messagingServiceSid: message.MessagingServiceSid,
                body: message.Message);

            _logger.LogInformation(
                "SMS sent via Twilio. Sid={Sid} To={To} OutboxId={OutboxId}",
                result.Sid, message.ToNumber, message.Id);

            await PersistOutboundTextMessageAsync(message, result, cancellationToken);

            return HandleResult.Ok(
                providerMessageSid: result.Sid,
                providerFromNumber: result.From?.ToString(),
                providerToNumber: result.To?.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Twilio send failed for OutboxId={OutboxId} To={To}", message.Id, message.ToNumber);
            return HandleResult.Fail(ex);
        }
    }

    private async Task PersistOutboundTextMessageAsync(
        TextMessageOutbox message,
        MessageResource twilioResult,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var contactId = message.RelatedType == RelatedType.Contact && message.RelatedId != Guid.Empty
            ? message.RelatedId
            : (Guid?)null;
        var communicationThreadId = message.ThreadId != Guid.Empty ? message.ThreadId : (Guid?)null;
        var messageTemplateId = message.TextMessageTemplateId != Guid.Empty ? message.TextMessageTemplateId : (Guid?)null;

        var media = new[]
        {
            message.Media1, message.Media2, message.Media3, message.Media4, message.Media5,
            message.Media6, message.Media7, message.Media8, message.Media9, message.Media10
        };

        var attachments = media.Where(m => !string.IsNullOrWhiteSpace(m)).ToArray();

        var fromNumber = Truncate(twilioResult.From?.ToString() ?? message.FromPhoneNumber ?? "Unknown", 30);
        var toNumber = Truncate(twilioResult.To?.ToString() ?? message.ToNumber ?? "Unknown", 30);

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        try
        {
            await conn.ExecuteAsync(new CommandDefinition(@"
                IF NOT EXISTS (
                    SELECT 1
                    FROM [TextMessages]
                    WHERE [ClientRequestId] = @ClientRequestId
                      AND [Direction] = 'Outbound'
                )
                BEGIN
                    INSERT INTO [TextMessages]
                    (
                        [Id],[TenantId],[ContactId],[AuthorType],[Purpose],[ClientRequestId],[DispatchStatus],
                        [ScheduleForDtm],[OccurredAtDtm],[DeliveredAtDtm],[AttachmentsJson],
                        [DispatchError],[Sid],[AccountSid],[MessagingServiceSid],
                        [FromNumber],[ToNumber],[Body],[Direction],[Status],
                        [NumSegments],[NumMedia],[SentDtm],[ErrorCode],[ErrorMessage],
                        [Price],[PriceUnit],[CommunicationThreadId],[MessageTemplateId],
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
                        @Price,@PriceUnit,@CommunicationThreadId,@MessageTemplateId,
                        @Media1,@Media2,@Media3,@Media4,@Media5,@Media6,@Media7,@Media8,@Media9,@Media10,
                        @CreationTime
                    )
                END",
                new
                {
                    Id = Guid.NewGuid(),
                    TenantId = message.TenantId,
                    ContactId = contactId,
                    AuthorType = "System",
                    Purpose = "Outbound",
                    ClientRequestId = message.Id,
                    DispatchStatus = "Sent",
                    ScheduleForDtm = now,
                    OccurredAtDtm = now,
                    DeliveredAtDtm = now,
                    AttachmentsJson = JsonSerializer.Serialize(attachments),
                    DispatchError = (string?)null,
                    Sid = Truncate(twilioResult.Sid, 36),
                    AccountSid = Truncate(message.AccountSid, 36),
                    MessagingServiceSid = Truncate(message.MessagingServiceSid, 36),
                    FromNumber = fromNumber,
                    ToNumber = toNumber,
                    Body = message.Message,
                    Direction = "Outbound",
                    Status = "Sent",
                    NumSegments = CalculateSegments(message.Message),
                    NumMedia = attachments.Length,
                    SentDtm = now,
                    ErrorCode = 0,
                    ErrorMessage = (string?)null,
                    Price = 0m,
                    PriceUnit = "USD",
                    CommunicationThreadId = communicationThreadId,
                    MessageTemplateId = messageTemplateId,
                    Media1 = message.Media1,
                    Media2 = message.Media2,
                    Media3 = message.Media3,
                    Media4 = message.Media4,
                    Media5 = message.Media5,
                    Media6 = message.Media6,
                    Media7 = message.Media7,
                    Media8 = message.Media8,
                    Media9 = message.Media9,
                    Media10 = message.Media10,
                    CreationTime = now
                },
                cancellationToken: cancellationToken));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist outbound text record for OutboxId={OutboxId}", message.Id);
        }
    }

    private static int CalculateSegments(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return 0;

        var length = body.Length;
        if (length <= 160)
            return 1;

        return (int)Math.Ceiling(length / 153.0);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
