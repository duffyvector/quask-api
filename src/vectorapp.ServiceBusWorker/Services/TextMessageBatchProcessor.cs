using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Handlers;
using vectorapp.ServiceBusWorker.Models;
using vectorapp.ServiceBusWorker.Resilience;


namespace vectorapp.ServiceBusWorker.Services;

/// <summary>
/// Polls TextMessageOutbox for Priority=Batch records on a longer interval with larger batch sizes.
/// </summary>
public class TextMessageBatchProcessor : BackgroundService
{
    private readonly string _connectionString;
    private readonly TextMessageHandler _handler;
    private readonly RetryPolicy _retry;
    private readonly BatchProcessingOptions _options;
    private readonly ResilienceOptions _resilience;
    private readonly ILogger<TextMessageBatchProcessor> _logger;

    public TextMessageBatchProcessor(
        IConfiguration configuration,
        TextMessageHandler handler,
        RetryPolicy retry,
        IOptions<ProcessingOptions> processingOptions,
        IOptions<ResilienceOptions> resilienceOptions,
        ILogger<TextMessageBatchProcessor> logger)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        _handler = handler;
        _retry = retry;
        _options = processingOptions.Value.Batch;
        _resilience = resilienceOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "TextMessageBatchProcessor started. PollInterval={Interval}s BatchSize={BatchSize}",
            _options.PollIntervalSeconds, _options.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in TextMessageBatchProcessor");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.PollIntervalSeconds), stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        var messages = await conn.QueryAsync<TextMessageOutbox>(@"
            WITH cte AS (
                SELECT TOP(@BatchSize) *
                FROM [TextMessageOutbox]
                WHERE [OutboxStatus] = @Pending
                  AND [OutboxPriority] = @Priority
                  AND ([ScheduleDeliveryDtm] IS NULL OR [ScheduleDeliveryDtm] <= SYSUTCDATETIME())
                  AND ([NextRetryDtm] IS NULL OR [NextRetryDtm] <= SYSUTCDATETIME())
                ORDER BY [CreationTime] ASC
            )
            UPDATE cte SET [OutboxStatus] = @Processing
            OUTPUT INSERTED.*",
            new
            {
                BatchSize = _options.BatchSize,
                Pending = (byte)OutboxStatus.Pending,
                Processing = (byte)OutboxStatus.Processing,
                Priority = (byte)OutboxPriority.Batch
            });

        foreach (var message in messages)
            await ProcessMessageAsync(conn, message, cancellationToken);
    }

    private async Task ProcessMessageAsync(SqlConnection conn, TextMessageOutbox message, CancellationToken cancellationToken)
    {
        var result = await _handler.HandleAsync(message, cancellationToken);

        if (result.Success)
        {
            await conn.ExecuteAsync(@"
                UPDATE [TextMessageOutbox]
                SET [OutboxStatus]=@Status, [SentDtm]=SYSUTCDATETIME()
                WHERE [Id]=@Id",
                new { Status = (byte)OutboxStatus.Sent, message.Id });
        }
        else
        {
            var newAttempts = message.Attempts + 1;
            var deadLetter = newAttempts >= _resilience.MaxAttempts;
            var nextStatus = deadLetter ? OutboxStatus.DeadLettered : OutboxStatus.Pending;
            var nextRetry = deadLetter ? (DateTime?)null : _retry.NextRetryAt(newAttempts);

            await conn.ExecuteAsync(@"
                UPDATE [TextMessageOutbox]
                SET [OutboxStatus]=@Status, [Attempts]=@Attempts, [NextRetryDtm]=@NextRetryDtm, [ErrorMessage]=@ErrorMessage
                WHERE [Id]=@Id",
                new { Status = (byte)nextStatus, Attempts = newAttempts, NextRetryDtm = nextRetry, ErrorMessage = result.Error, message.Id });

            _logger.LogWarning(
                "TextMessageOutbox Id={Id} failed (attempt {Attempts}/{Max}). DeadLettered={Dead}. Error={Error}",
                message.Id, newAttempts, _resilience.MaxAttempts, deadLetter, result.Error);
        }
    }
}
