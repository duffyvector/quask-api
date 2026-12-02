using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditHTMLTemplateDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(HTMLTemplateConsts.MaxNameLength, MinimumLength = HTMLTemplateConsts.MinNameLength)]
    public string Name { get; set; }

    public string HTML { get; set; }
    
    public Guid? ExportJobId { get; set; }
    public string Json { get; set; }
    public Guid? TemplateRecordTypeId { get; set; }
    public bool IsActive { get; set; }
    public bool IsAutomated { get; set; }

}