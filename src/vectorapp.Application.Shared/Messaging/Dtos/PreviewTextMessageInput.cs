using System;
using vectorapp.crm;

namespace vectorapp.Messaging.Dtos;

public class PreviewTextMessageInput
{
    public Guid TextMessageTemplateId { get; set; }

    public Guid? ContactId { get; set; }

    public string RelatedType { get; set; }

    public Guid? RelatedId { get; set; }
}

public class QueueTextMessageInput
{
    public Guid TextMessageTemplateId { get; set; }

    public Guid? ConnectionId { get; set; }

    public Guid ContactId { get; set; }

    public RelatedType RelatedType { get; set; }

    public Guid RelatedId { get; set; }

    public Guid? ContactInformationId { get; set; }

    public Guid? ThreadId { get; set; }

    public Guid? ConversationId { get; set; }

    public string ToNumber { get; set; }

    public string Message { get; set; }

    public DateTime? ScheduleDeliveryDtm { get; set; }

    public OutboxPriority OutboxPriority { get; set; } = OutboxPriority.Realtime;
}
