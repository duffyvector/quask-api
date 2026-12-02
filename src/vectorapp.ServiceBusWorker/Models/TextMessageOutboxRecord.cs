namespace vectorapp.ServiceBusWorker.Models;

public record TextMessageOutboxRecord
{
    public Guid Id { get; set; }
    public Guid CorrelationId { get; set; }
    public Guid ConnectionId { get; set; }
    public int TenantId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? ThreadId { get; set; }
    public string To { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public OutboxPriority Priority { get; set; }
    public OutboxStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public string? LastError { get; set; }
}
