using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class MessageTemplateDto : EntityDto<Guid>
{
    public string Message { get; set; }

    public string Category { get; set; }

    public Guid? TemplateRecordTypeId { get; set; }

    public string TemplateRecordTypeName { get; set; }

    public TextMessagePurpose TextMessagePurpose { get; set; }

    public string Name { get; set; }

    public bool Disabled { get; set; }

}