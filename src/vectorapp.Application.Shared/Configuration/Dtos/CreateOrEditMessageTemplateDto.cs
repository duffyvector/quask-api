using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditMessageTemplateDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(MessageTemplateConsts.MaxMessageLength, MinimumLength = MessageTemplateConsts.MinMessageLength)]
    public string Message { get; set; }

    [StringLength(MessageTemplateConsts.MaxCategoryLength, MinimumLength = MessageTemplateConsts.MinCategoryLength)]
    public string Category { get; set; }

    public Guid? TemplateRecordTypeId { get; set; }

    public TextMessagePurpose TextMessagePurpose { get; set; } = TextMessagePurpose.Transactional;

    [Required]
    [StringLength(MessageTemplateConsts.MaxNameLength, MinimumLength = MessageTemplateConsts.MinNameLength)]
    public string Name { get; set; }

    public bool Disabled { get; set; }

}