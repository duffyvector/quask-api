namespace vectorapp.ServiceBusWorker.Models.Payloads;

public class EmailPayload
{
    public string To { get; set; } = string.Empty;
    public string ToName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public string? TextBody { get; set; }
    public Guid? ContactId { get; set; }
}
