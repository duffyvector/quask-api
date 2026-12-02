namespace vectorapp.ServiceBusWorker.Models.Payloads;

public class InboundTextPayload
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? Provider { get; set; }           // "Twilio" | "other"
    public string? ProviderMessageSid { get; set; } // Twilio MessageSid for dedup
    public Guid? ConnectionId { get; set; }
    public Dictionary<string, string> RawFields { get; set; } = new();
}
