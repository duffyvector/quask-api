using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Handlers;
using vectorapp.ServiceBusWorker.Models;
using vectorapp.ServiceBusWorker.Models.Payloads;

namespace vectorapp.ServiceBusWorker.Services;

public class OutboundTextSubscriberService : BackgroundService
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusOptions _options;
    private readonly string _connectionString;
    private readonly TextMessageHandler _handler;
    private readonly ILogger<OutboundTextSubscriberService> _logger;
    private ServiceBusProcessor? _processor;

    public OutboundTextSubscriberService(
        ServiceBusClient client,
        IOptions<ServiceBusOptions> options,
        IConfiguration configuration,
        TextMessageHandler handler,
        ILogger<OutboundTextSubscriberService> logger)
    {
        _client = client;
        _options = options.Value;
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        _handler = handler;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var topic = _options.Topics.OutboundTexts;
        var subscription = _options.Subscriptions.OutboundTexts;

        if (string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(subscription))
        {
            _logger.LogWarning("OutboundTextSubscriberService: topic or subscription not configured. Skipping.");
            return;
        }

        _processor = _client.CreateProcessor(topic, subscription, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 5
        });

        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += ProcessErrorAsync;

        _logger.LogInformation("OutboundTextSubscriberService starting. Topic={Topic} Subscription={Subscription}", topic, subscription);

        await _processor.StartProcessingAsync(stoppingToken);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (TaskCanceledException) { }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<OutboundTextPayload>(args.Message.Body.ToString());
            if (payload is null || payload.OutboxId == Guid.Empty)
            {
                await args.DeadLetterMessageAsync(args.Message, "InvalidPayload", "Missing OutboxId");
                return;
            }

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(args.CancellationToken);

            var message = await conn.QueryFirstOrDefaultAsync<TextMessageOutbox>(@"
                UPDATE [TextMessageOutbox]
                SET [OutboxStatus] = @Processing
                OUTPUT INSERTED.*
                WHERE [Id] = @Id AND [OutboxStatus] = @Queued;",
                new
                {
                    Id = payload.OutboxId,
                    Queued = (byte)OutboxStatus.Queued,
                    Processing = (byte)OutboxStatus.Processing
                });

            if (message is null)
            {
                _logger.LogInformation("OutboundTextSubscriberService: OutboxId={OutboxId} not pending; skipping.", payload.OutboxId);
                await args.CompleteMessageAsync(args.Message);
                return;
            }

            var creds = await conn.QueryFirstOrDefaultAsync(@"
                SELECT TwilioAccountSid AS AccountSid,
                       TwilioAuthToken AS AuthToken,
                       TwilioFromNumber AS FromPhoneNumber,
                       TwilioMessageService AS MessagingServiceSid
                FROM [Connections]
                WHERE [Id] = @ConnectionId", new { message.ConnectionId });

            if (creds != null)
            {
                message.AccountSid = creds.AccountSid;
                message.AuthToken = creds.AuthToken;
                message.FromPhoneNumber = creds.FromPhoneNumber;
                message.MessagingServiceSid = creds.MessagingServiceSid;
            }

            var result = await _handler.HandleAsync(message, args.CancellationToken);

            if (result.Success)
            {
                await conn.ExecuteAsync(@"
                    UPDATE [TextMessageOutbox]
                    SET [OutboxStatus] = @Status,
                        [SentDtm] = SYSUTCDATETIME(),
                        [ErrorMessage] = NULL
                    WHERE [Id] = @Id",
                    new { Status = (byte)OutboxStatus.Sent, Id = message.Id });
            }
            else
            {
                await conn.ExecuteAsync(@"
                    UPDATE [TextMessageOutbox]
                    SET [OutboxStatus] = @Status,
                        [Attempts] = [Attempts] + 1,
                        [ErrorMessage] = @ErrorMessage,
                        [NextRetryDtm] = DATEADD(second, 30, SYSUTCDATETIME())
                    WHERE [Id] = @Id",
                    new { Status = (byte)OutboxStatus.Pending, ErrorMessage = result.Error, Id = message.Id });
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OutboundTextSubscriberService failed. MessageId={MessageId}", args.Message.MessageId);
            try { await args.AbandonMessageAsync(args.Message); } catch { }
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "OutboundTextSubscriberService error. EntityPath={Path} Source={Source}", args.EntityPath, args.ErrorSource);
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}
