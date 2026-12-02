using System;
using System.Collections.Generic;

namespace vectorapp.Messaging.Dtos;

public class TextMessagePreviewDto
{
    public Guid TextMessageTemplateId { get; set; }

    public string TemplateMessage { get; set; }

    public string HydratedMessage { get; set; }

    public Guid? ContactId { get; set; }

    public string ToNumber { get; set; }

    public Guid? ContactInformationId { get; set; }

    public List<string> UnresolvedTokens { get; set; } = new();

    public Dictionary<string, string> MergeFields { get; set; } = new();
}

public class EmailMessagePreviewDto
{
    public Guid EmailTemplateId { get; set; }

    public string TemplateSubject { get; set; }

    public string TemplateHtml { get; set; }

    public string HydratedSubject { get; set; }

    public string HydratedHtml { get; set; }

    public string HydratedText { get; set; }

    public Guid? ContactId { get; set; }

    public string EmailTo { get; set; }

    public Guid? ContactInformationId { get; set; }

    public List<string> UnresolvedTokens { get; set; } = new();

    public Dictionary<string, string> MergeFields { get; set; } = new();
}

public class QueueMessageResultDto
{
    public Guid QueueId { get; set; }

    public Guid CorrelationId { get; set; }

    public string MessageType { get; set; }
}
