using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Models;
using vectorapp.ServiceBusWorker.Models.Payloads;
using vectorapp.ServiceBusWorker.Resilience;

namespace vectorapp.ServiceBusWorker.Services;

/// <summary>
/// Polls for Priority=RealTime outbox records, marks them as Queued,
/// and dispatches OutboundText payloads to Service Bus.
/// </summary>
public class RealTimeOutboxProcessor : BackgroundService
{
    private readonly string _connectionString;
    private readonly ServiceBusClient _serviceBusClient;
    private readonly ServiceBusOptions _serviceBusOptions;
    private readonly RetryPolicy _retry;
    private readonly RealTimeProcessingOptions _options;
    private readonly ResilienceOptions _resilience;
    private readonly ILogger<RealTimeOutboxProcessor> _logger;

    public RealTimeOutboxProcessor(
        IConfiguration configuration,
        ServiceBusClient serviceBusClient,
        IOptions<ServiceBusOptions> serviceBusOptions,
        RetryPolicy retry,
        IOptions<ProcessingOptions> processingOptions,
        IOptions<ResilienceOptions> resilienceOptions,
        ILogger<RealTimeOutboxProcessor> logger)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        _serviceBusClient = serviceBusClient;
        _serviceBusOptions = serviceBusOptions.Value;
        _retry = retry;
        _options = processingOptions.Value.RealTime;
        _resilience = resilienceOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var topic = _serviceBusOptions.Topics.OutboundTexts;
        if (string.IsNullOrWhiteSpace(topic))
        {
            _logger.LogWarning("RealTimeOutboxProcessor: ServiceBus:Topics:OutboundTexts not configured. Skipping.");
            return;
        }

        _logger.LogInformation(
            "RealTimeOutboxProcessor started. PollInterval={Interval}ms BatchSize={BatchSize} Topic={Topic}",
            _options.PollIntervalMs, _options.BatchSize, topic);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in RealTimeOutboxProcessor");
            }

            await Task.Delay(_options.PollIntervalMs, stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        var messages = (await conn.QueryAsync<TextMessageOutbox>(@"
            SET NOCOUNT ON;

            DECLARE @ids TABLE (Id UNIQUEIDENTIFIER);

            UPDATE TOP(@BatchSize) o
            SET o.[OutboxStatus] = @Queued
            OUTPUT INSERTED.Id INTO @ids
            FROM [TextMessageOutbox] o
            WHERE o.[OutboxStatus] = @Pending
              AND o.[OutboxPriority] = @Priority
              AND (o.[ScheduleDeliveryDtm] IS NULL OR o.[ScheduleDeliveryDtm] <= SYSUTCDATETIME())
              AND (o.[NextRetryDtm] IS NULL OR o.[NextRetryDtm] <= SYSUTCDATETIME());

            SELECT o.*
            FROM [TextMessageOutbox] o
            INNER JOIN @ids i ON i.Id = o.Id;",
            new
            {
                BatchSize = _options.BatchSize,
                Pending = (byte)OutboxStatus.Pending,
                Queued = (byte)OutboxStatus.Queued,
                Priority = (byte)OutboxPriority.RealTime
            })).ToList();

        if (messages.Count == 0)
            return;

        var sender = _serviceBusClient.CreateSender(_serviceBusOptions.Topics.OutboundTexts);
        foreach (var message in messages)
        {
            await DispatchMessageAsync(conn, sender, message, cancellationToken);
        }
    }

    private async Task DispatchMessageAsync(
        SqlConnection conn,
        ServiceBusSender sender,
        TextMessageOutbox message,
        CancellationToken cancellationToken)
    {
        var payload = new OutboundTextPayload
        {
            OutboxId = message.Id,
            TenantId = message.TenantId
        };

        var sbMessage = new ServiceBusMessage(JsonSerializer.Serialize(payload))
        {
            CorrelationId = message.ConversationId.ToString(),
            Subject = "OutboundText",
            ApplicationProperties =
            {
                ["OutboxId"] = message.Id.ToString()
            }
        };

        if (message.TenantId.HasValue)
        {
            sbMessage.ApplicationProperties["TenantId"] = message.TenantId.Value.ToString();
        }

        try
        {
            await sender.SendMessageAsync(sbMessage, cancellationToken);

            await conn.ExecuteAsync(@"
                UPDATE [TextMessageOutbox]
                SET [ErrorMessage] = NULL
                WHERE [Id] = @Id AND [OutboxStatus] = @Queued",
                new { Id = message.Id, Queued = (byte)OutboxStatus.Queued });
        }
        catch (Exception ex)
        {
            var newAttempts = message.Attempts + 1;
            var deadLetter = newAttempts >= _resilience.MaxAttempts;
            var nextStatus = deadLetter ? OutboxStatus.DeadLettered : OutboxStatus.Pending;
            var nextRetry = deadLetter ? (DateTime?)null : _retry.NextRetryAt(newAttempts);

            await conn.ExecuteAsync(@"
                UPDATE [TextMessageOutbox]
                SET [OutboxStatus]=@Status,
                    [Attempts]=@Attempts,
                    [NextRetryDtm]=@NextRetryDtm,
                    [ErrorMessage]=@ErrorMessage
                WHERE [Id]=@Id",
                new
                {
                    Status = (byte)nextStatus,
                    Attempts = newAttempts,
                    NextRetryDtm = nextRetry,
                    ErrorMessage = ex.Message,
                    message.Id
                });

            _logger.LogWarning(ex,
                "Failed to enqueue OutboxId={Id} to Service Bus (attempt {Attempts}/{Max}). DeadLettered={Dead}",
                message.Id, newAttempts, _resilience.MaxAttempts, deadLetter);
        }
    }
}
