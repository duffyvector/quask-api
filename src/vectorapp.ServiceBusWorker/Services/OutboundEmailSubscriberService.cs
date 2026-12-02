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

public class OutboundEmailSubscriberService : BackgroundService
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusOptions _options;
    private readonly string _connectionString;
    private readonly EmailMessageHandler _handler;
    private readonly ILogger<OutboundEmailSubscriberService> _logger;
    private ServiceBusProcessor? _processor;

    public OutboundEmailSubscriberService(
        ServiceBusClient client,
        IOptions<ServiceBusOptions> options,
        IConfiguration configuration,
        EmailMessageHandler handler,
        ILogger<OutboundEmailSubscriberService> logger)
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
        var topic = _options.Topics.OutboundEmails;
        var subscription = _options.Subscriptions.OutboundEmails;

        if (string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(subscription))
        {
            _logger.LogWarning("OutboundEmailSubscriberService: topic or subscription not configured. Skipping.");
            return;
        }

        _processor = _client.CreateProcessor(topic, subscription, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 5
        });

        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += ProcessErrorAsync;

        _logger.LogInformation("OutboundEmailSubscriberService starting. Topic={Topic} Subscription={Subscription}", topic, subscription);

        await _processor.StartProcessingAsync(stoppingToken);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (TaskCanceledException) { }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<OutboundEmailPayload>(args.Message.Body.ToString());
            if (payload is null || payload.EmailQueueId == Guid.Empty)
            {
                await args.DeadLetterMessageAsync(args.Message, "InvalidPayload", "Missing EmailQueueId");
                return;
            }

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(args.CancellationToken);

            var message = await conn.QueryFirstOrDefaultAsync<EmailQueueMessage>(@"
                UPDATE [EmailQueues]
                SET [Status] = 'Sending',
                    [RetryCount] = [RetryCount] + 1
                OUTPUT INSERTED.*
                WHERE [Id] = @Id AND [Status] = 'Pending';",
                new { Id = payload.EmailQueueId });

            if (message is null)
            {
                _logger.LogInformation("OutboundEmailSubscriberService: EmailQueueId={EmailQueueId} not pending; skipping.", payload.EmailQueueId);
                await args.CompleteMessageAsync(args.Message);
                return;
            }

            var result = await _handler.HandleAsync(message, args.CancellationToken);

            if (result.Success)
            {
                await conn.ExecuteAsync(@"
                    UPDATE [EmailQueues]
                    SET [Status] = 'Sent',
                        [SentDtm] = SYSUTCDATETIME(),
                        [ErrorMessage] = NULL,
                        [NextRetryTime] = NULL
                    WHERE [Id] = @Id",
                    new { Id = message.Id });
            }
            else
            {
                var shouldRetry = message.RetryCount < message.MaxRetries;
                await conn.ExecuteAsync(@"
                    UPDATE [EmailQueues]
                    SET [Status] = @Status,
                        [ErrorMessage] = @ErrorMessage,
                        [NextRetryTime] = @NextRetryTime
                    WHERE [Id] = @Id",
                    new
                    {
                        Status = shouldRetry ? "Pending" : "Failed",
                        ErrorMessage = result.Error,
                        NextRetryTime = shouldRetry ? DateTime.UtcNow.AddMinutes(1) : (DateTime?)null,
                        Id = message.Id
                    });
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OutboundEmailSubscriberService failed. MessageId={MessageId}", args.Message.MessageId);
            try { await args.AbandonMessageAsync(args.Message); } catch { }
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "OutboundEmailSubscriberService error. EntityPath={Path} Source={Source}", args.EntityPath, args.ErrorSource);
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
