namespace vectorapp.ServiceBusWorker.Configuration;

public class ServiceBusOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public ServiceBusTopics Topics { get; set; } = new();
    public ServiceBusSubscriptions Subscriptions { get; set; } = new();
}

public class ServiceBusTopics
{
    public string InboundTexts { get; set; } = "inbound-texts";
    public string OutboundTexts { get; set; } = "outbound-texts";
    public string OutboundEmails { get; set; } = "outbound-emails";
    public string DomainEvents { get; set; } = "domain-events";
}

public class ServiceBusSubscriptions
{
    public string InboundTexts { get; set; } = "worker-subscription";
    public string OutboundTexts { get; set; } = "worker-outbound-texts";
    public string OutboundEmails { get; set; } = "worker-outbound-emails";
}
