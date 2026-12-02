using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class ImportTemplateDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string Description { get; set; }

    public string FileType { get; set; }

    public string TargetTableName { get; set; }

    public string ImportStrategy { get; set; }
    public string FileLink { get; set; }
    public bool FileMapped { get; set; }
    public bool Active { get; set; }

}