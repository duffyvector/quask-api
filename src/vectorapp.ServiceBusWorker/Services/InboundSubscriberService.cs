using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Handlers;
using vectorapp.ServiceBusWorker.Models.Payloads;

namespace vectorapp.ServiceBusWorker.Services;

/// <summary>
/// Subscribes to the inbound-texts Service Bus topic and delegates to InboundTextHandler.
/// Sessions are enabled so messages from the same contact/thread are ordered.
/// </summary>
public class InboundSubscriberService : BackgroundService
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusOptions _options;
    private readonly InboundTextHandler _inboundHandler;
    private readonly ILogger<InboundSubscriberService> _logger;
    private ServiceBusSessionProcessor? _processor;

    public InboundSubscriberService(
        ServiceBusClient client,
        IOptions<ServiceBusOptions> options,
        InboundTextHandler inboundHandler,
        ILogger<InboundSubscriberService> logger)
    {
        _client = client;
        _options = options.Value;
        _inboundHandler = inboundHandler;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var topic = _options.Topics.InboundTexts;
        var subscription = _options.Subscriptions.InboundTexts;

        if (string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(subscription))
        {
            _logger.LogWarning("InboundSubscriberService: topic or subscription not configured. Skipping.");
            return;
        }

        _processor = _client.CreateSessionProcessor(topic, subscription, new ServiceBusSessionProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentSessions = 10,
            MaxConcurrentCallsPerSession = 1  // preserve ordering per session (ContactId/ThreadId)
        });

        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += ProcessErrorAsync;

        _logger.LogInformation(
            "InboundSubscriberService starting. Topic={Topic} Subscription={Subscription}",
            topic, subscription);

        await _processor.StartProcessingAsync(stoppingToken);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (TaskCanceledException) { }
    }

    private async Task ProcessMessageAsync(ProcessSessionMessageEventArgs args)
    {
        var raw = args.Message.Body.ToString();
        var correlationId = Guid.TryParse(args.Message.CorrelationId, out var cid) ? cid : Guid.NewGuid();
        int? tenantId = args.Message.ApplicationProperties.TryGetValue("TenantId", out var t)
            ? int.TryParse(t?.ToString(), out var tid) ? tid : null
            : null;
        Guid? connectionId = args.Message.ApplicationProperties.TryGetValue("ConnectionId", out var c)
            ? Guid.TryParse(c?.ToString(), out var connId) ? connId : null
            : null;

        try
        {
            var payload = JsonSerializer.Deserialize<InboundTextPayload>(raw);
            if (payload is null)
            {
                _logger.LogWarning("InboundSubscriberService: received null/invalid payload. MessageId={Id}", args.Message.MessageId);
                await args.DeadLetterMessageAsync(args.Message, "InvalidPayload", "Deserialized payload was null.");
                return;
            }

            await _inboundHandler.HandleAsync(payload, correlationId, tenantId, connectionId, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex,
                "InboundSubscriberService: invalid JSON payload. MessageId={Id} DeliveryCount={DeliveryCount}",
                args.Message.MessageId,
                args.Message.DeliveryCount);

            await args.DeadLetterMessageAsync(
                args.Message,
                "InvalidPayloadJson",
                Truncate(ex.Message, 4096));
        }
        catch (SqlException ex) when (!IsTransientSqlException(ex))
        {
            _logger.LogError(ex,
                "InboundSubscriberService: non-transient SQL failure. MessageId={Id} DeliveryCount={DeliveryCount} SqlNumber={SqlNumber}",
                args.Message.MessageId,
                args.Message.DeliveryCount,
                ex.Number);

            await args.DeadLetterMessageAsync(
                args.Message,
                $"SqlNonTransient_{ex.Number}",
                Truncate(ex.Message, 4096));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "InboundSubscriberService: failed to process message. MessageId={Id} DeliveryCount={DeliveryCount}",
                args.Message.MessageId,
                args.Message.DeliveryCount);

            try { await args.AbandonMessageAsync(args.Message); }
            catch { /* ignore */ }
        }
    }

    private static bool IsTransientSqlException(SqlException ex)
    {
        return ex.Number is
            -2 or     // timeout
            53 or     // network path not found
            1205 or   // deadlock victim
            4060 or   // cannot open database requested by login
            40197 or  // Azure SQL transient error
            40501 or  // Azure SQL service busy
            40613 or  // Azure SQL database unavailable
            49918 or 49919 or 49920;
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength];
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception,
            "InboundSubscriberService error. EntityPath={Path} ErrorSource={Source}",
            args.EntityPath, args.ErrorSource);
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            _logger.LogInformation("InboundSubscriberService stopping.");
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }
        await base.StopAsync(cancellationToken);
    }
}
