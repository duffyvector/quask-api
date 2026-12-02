namespace vectorapp.ServiceBusWorker.Configuration;

public class ProcessingOptions
{
    public RealTimeProcessingOptions RealTime { get; set; } = new();
    public BatchProcessingOptions Batch { get; set; } = new();
    public ScheduledProcessingOptions Scheduled { get; set; } = new();
}

public class RealTimeProcessingOptions
{
    public int PollIntervalMs { get; set; } = 500;
    public int BatchSize { get; set; } = 10;
}

public class BatchProcessingOptions
{
    public int PollIntervalSeconds { get; set; } = 300;
    public int BatchSize { get; set; } = 200;
}

public class ScheduledProcessingOptions
{
    public int ActivatorIntervalSeconds { get; set; } = 30;
}
