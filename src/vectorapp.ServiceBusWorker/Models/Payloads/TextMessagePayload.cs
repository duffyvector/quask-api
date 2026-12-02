namespace vectorapp.ServiceBusWorker.Models.Payloads;

public class TextMessagePayload
{
    public string To { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Guid? ContactId { get; set; }
    public Guid? ThreadId { get; set; }
    /// <summary>
    /// The Id of the Connections table row that holds the Twilio credentials for this send.
    /// </summary>
    public Guid? ConnectionId { get; set; }
}
