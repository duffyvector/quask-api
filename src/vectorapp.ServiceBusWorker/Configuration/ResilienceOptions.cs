namespace vectorapp.ServiceBusWorker.Configuration;

public class ResilienceOptions
{
    public int MaxAttempts { get; set; } = 3;
    public int[] BackoffSeconds { get; set; } = [5, 30, 120];

    public TimeSpan GetBackoff(int attempt)
    {
        var index = Math.Clamp(attempt, 0, BackoffSeconds.Length - 1);
        return TimeSpan.FromSeconds(BackoffSeconds[index]);
    }
}
