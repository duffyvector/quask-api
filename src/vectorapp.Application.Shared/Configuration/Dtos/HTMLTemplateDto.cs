using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class HTMLTemplateDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string HTML { get; set; }

    public Guid? ExportJobId { get; set; }
    public string Json { get; set; }
    public Guid? TemplateRecordTypeId { get; set; }
    public virtual bool IsActive { get; set; }
    public virtual bool IsAutomated { get; set; }


}