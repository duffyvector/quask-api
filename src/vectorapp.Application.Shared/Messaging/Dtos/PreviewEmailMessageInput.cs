using System;

namespace vectorapp.Messaging.Dtos;

public class PreviewEmailMessageInput
{
    public Guid EmailTemplateId { get; set; }

    public Guid? ContactId { get; set; }

    public string RelatedType { get; set; }

    public Guid? RelatedId { get; set; }
}

public class QueueEmailMessageInput
{
    public Guid EmailTemplateId { get; set; }

    public Guid? ConnectionId { get; set; }

    public Guid ContactId { get; set; }

    public string EmailTo { get; set; }

    public string EmailFrom { get; set; }

    public string EmailCc { get; set; }

    public string EmailBcc { get; set; }

    public string Subject { get; set; }

    public string Content { get; set; }

    public string RelatedType { get; set; }

    public Guid? RelatedId { get; set; }

    public DateTime? ScheduleForDtm { get; set; }
}
