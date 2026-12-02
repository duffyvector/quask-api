namespace vectorapp.ServiceBusWorker.Models.Payloads;

public class OutboundEmailPayload
{
    public Guid EmailQueueId { get; set; }
    public int? TenantId { get; set; }
}
