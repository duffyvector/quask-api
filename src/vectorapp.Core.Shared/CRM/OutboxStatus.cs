namespace vectorapp.crm
{
    public enum OutboxStatus
    {
        Pending = 0,
        Processing = 1,
        Sent = 2,
        Failed = 3,
        DeadLettered = 4
    }
}
