namespace vectorapp.ServiceBusWorker.Models.Payloads;

/// <summary>
/// Generic domain event payload. AI and future services consume this from domain-events topic.
/// </summary>
public class DomainEventPayload
{
    public string EventType { get; set; } = string.Empty;   // e.g. "InboundTextReceived"
    public string EntityType { get; set; } = string.Empty;  // e.g. "InboxMessage"
    public Guid EntityId { get; set; }
    public int? TenantId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? ThreadId { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
