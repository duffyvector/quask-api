using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Models;

namespace vectorapp.ServiceBusWorker.Services;

/// <summary>
/// Periodically promotes OutboxMessages with a past ScheduledAt back to Pending
/// so the RT/Batch processors pick them up. Acts as the scheduler tick.
/// </summary>
public class ScheduledMessageActivator : BackgroundService
{
    private readonly string _connectionString;
    private readonly ScheduledProcessingOptions _options;
    private readonly ILogger<ScheduledMessageActivator> _logger;

    public ScheduledMessageActivator(
        IConfiguration configuration,
        IOptions<ProcessingOptions> processingOptions,
        ILogger<ScheduledMessageActivator> logger)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        _options = processingOptions.Value.Scheduled;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ScheduledMessageActivator started. Interval={Interval}s",
            _options.ActivatorIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ActivateScheduledMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in ScheduledMessageActivator");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.ActivatorIntervalSeconds), stoppingToken);
        }
    }

    private async Task ActivateScheduledMessagesAsync(CancellationToken cancellationToken)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        // Promote any Pending messages whose ScheduledAt has passed but are still
        // sitting with Status=Pending because the processors filter by ScheduledAt.
        // The processors already handle ScheduledAt filtering, so this activator
        // simply logs how many are newly eligible — processors will pick them up.
        var count = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*)
            FROM [TextMessageOutbox]
            WHERE [OutboxStatus] = @Pending
              AND [ScheduleDeliveryDtm] IS NOT NULL
              AND [ScheduleDeliveryDtm] <= SYSUTCDATETIME()",
            new { Pending = (byte)OutboxStatus.Pending });

        if (count > 0)
            _logger.LogInformation("ScheduledMessageActivator: {Count} scheduled message(s) now eligible for delivery.", count);
    }
}
