namespace vectorapp.ServiceBusWorker.Models;

public class EmailQueueMessage
{
    public Guid Id { get; set; }
    public string? Subject { get; set; }
    public string? Content { get; set; }
    public string? EmailTo { get; set; }
    public string? EmailFrom { get; set; }
    public string? EmailCC { get; set; }
    public string? EmailBCC { get; set; }
    public string? Status { get; set; }
    public DateTime? SentDtm { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public DateTime? NextRetryTime { get; set; }
    public Guid? ConnectionId { get; set; }
}
