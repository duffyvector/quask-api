using System;
using System.Collections.Generic;

namespace vectorapp.crm.Dtos;

public class CommunicationComposerContextDto
{
    public Guid ContactId { get; set; }

    public string ContactName { get; set; }

    public string RelatedType { get; set; }

    public Guid RelatedId { get; set; }

    public string RelatedLabel { get; set; }

    public string ToNumber { get; set; }

    public Guid? ContactInformationId { get; set; }

    public Guid? LastThreadId { get; set; }

    public List<CommunicationComposerConnectionOptionDto> Connections { get; set; } = new();

    public List<CommunicationComposerTemplateOptionDto> Templates { get; set; } = new();
}

public class CommunicationComposerConnectionOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }
}

public class CommunicationComposerTemplateOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public string TemplateRecordTypeName { get; set; }
}
