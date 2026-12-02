namespace vectorapp.ServiceBusWorker.Models;

/// <summary>
/// Dapper read model that maps directly to the [TextMessageOutbox] table.
/// </summary>
public class TextMessageOutbox
{
    public Guid Id { get; set; }
    public int? TenantId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid TextMessageTemplateId { get; set; }
    public OutboxPriority OutboxPriority { get; set; }
    public OutboxStatus OutboxStatus { get; set; }
    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime SentDtm { get; set; }
    public DateTime ScheduleDeliveryDtm { get; set; }
    public int MediaCount { get; set; }
    public string? Media1 { get; set; }
    public string? Media2 { get; set; }
    public string? Media3 { get; set; }
    public string? Media4 { get; set; }
    public string? Media5 { get; set; }
    public string? Media6 { get; set; }
    public string? Media7 { get; set; }
    public string? Media8 { get; set; }
    public string? Media9 { get; set; }
    public string? Media10 { get; set; }
    public DateTime NextRetryDtm { get; set; }
    public int Attempts { get; set; }
    public RelatedType RelatedType { get; set; }
    public Guid ThreadId { get; set; }
    public Guid RelatedId { get; set; }
    public Guid ConnectionId { get; set; }
    public string? ToNumber { get; set; }
    public Guid? ContactInformationId { get; set; }
    public DateTime CreationTime { get; set; }

    // Resolved from Connections JOIN — populated at fetch time, no separate lookup needed
    public string? AccountSid { get; set; }
    public string? AuthToken { get; set; }
    public string? FromPhoneNumber { get; set; }
    public string? MessagingServiceSid { get; set; }
}

public enum OutboxPriority : byte
{
    RealTime = 0,
    Batch = 1
}

public enum OutboxStatus : byte
{
    Pending = 0,
    Processing = 1,
    Sent = 2,
    Failed = 3,
    DeadLettered = 4,
    Queued = 5
}

public enum RelatedType : int
{
    Contact = 0,
    Lead = 1,
    Customer = 2,
    Opportunity = 3
}

public static class MessageTypes
{
    public const string TextMessage = "TextMessage";
}
