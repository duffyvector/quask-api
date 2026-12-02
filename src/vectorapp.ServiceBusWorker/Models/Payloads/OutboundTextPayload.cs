namespace vectorapp.ServiceBusWorker.Models.Payloads;

public class OutboundTextPayload
{
    public Guid OutboxId { get; set; }
    public int? TenantId { get; set; }
}
