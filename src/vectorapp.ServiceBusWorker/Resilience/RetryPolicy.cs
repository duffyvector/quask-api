using vectorapp.ServiceBusWorker.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace vectorapp.ServiceBusWorker.Resilience;

public class RetryPolicy
{
    private readonly ResilienceOptions _options;
    private readonly ILogger<RetryPolicy> _logger;

    public RetryPolicy(IOptions<ResilienceOptions> options, ILogger<RetryPolicy> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool ShouldDeadLetter(int attempts) =>
        attempts >= _options.MaxAttempts;

    public DateTime NextRetryAt(int attempts)
    {
        var backoff = _options.GetBackoff(attempts);
        return DateTime.UtcNow.Add(backoff);
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken,
        string operationName = "operation")
    {
        int attempt = 0;
        while (true)
        {
            try
            {
                return await action(cancellationToken);
            }
            catch (Exception ex) when (attempt < _options.MaxAttempts - 1)
            {
                attempt++;
                var delay = _options.GetBackoff(attempt);
                _logger.LogWarning(ex,
                    "{Operation} failed (attempt {Attempt}/{Max}). Retrying in {Delay}s",
                    operationName, attempt, _options.MaxAttempts, delay.TotalSeconds);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
