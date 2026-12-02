using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class ImportColumnMappingDto : EntityDto<Guid>
{
    public string SourceColumnName { get; set; }

    public string TargetColumnName { get; set; }

    public string DataType { get; set; }

    public long RowsProcessed { get; set; }

    public long ValidationErrors { get; set; }

    public Guid? ImportJobId { get; set; }

    public Guid? TemplateColumnDefinitionId { get; set; }

}