using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditEmailTemplateDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(EmailTemplateConsts.MaxNameLength, MinimumLength = EmailTemplateConsts.MinNameLength)]
    public string Name { get; set; }

    public string Json { get; set; }

    public string Html { get; set; }

    [Required]
    [StringLength(EmailTemplateConsts.MaxSubjectLength, MinimumLength = EmailTemplateConsts.MinSubjectLength)]
    public string Subject { get; set; }

    public string Attachments { get; set; }

    public string Cc { get; set; }

}