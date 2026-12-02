namespace vectorapp.ServiceBusWorker.Models;

public class InboxMessage
{
    public Guid Id { get; set; }
    public Guid CorrelationId { get; set; }
    public string MessageType { get; set; } = string.Empty;  // InboundText | InboundEmail
    public InboxStatus Status { get; set; }
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;      // full raw JSON from provider
    public int? TenantId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? ThreadId { get; set; }
    public Guid? ConversationId { get; set; }                 // AI session context (future)
    public Guid? ConnectionId { get; set; }
    public bool AiTriggered { get; set; }
    public DateTime ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? LastError { get; set; }
}

public enum InboxStatus : byte
{
    New = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3
}

public static class InboundMessageTypes
{
    public const string InboundText = "InboundText";
    public const string InboundEmail = "InboundEmail";
}
