using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class EmailTemplateDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string Json { get; set; }

    public string Html { get; set; }

    public string Subject { get; set; }

    public string Attachments { get; set; }

    public string Cc { get; set; }

}