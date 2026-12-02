using System;

namespace vectorapp.ReferenceData.Dtos;

public class ReferenceMessageTemplateOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; }

    public Guid? TemplateRecordTypeId { get; set; }

    public string TemplateRecordTypeName { get; set; }
}
