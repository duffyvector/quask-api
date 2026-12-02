using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllTemplateColumnDefinitionsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string SourceColumnNameFilter { get; set; }

    public string TargetColumnNameFilter { get; set; }

    public string DataTypeFilter { get; set; }

    public int? IsNullableFilter { get; set; }

    public int? IsKeyFilter { get; set; }
    public Guid? ImportTemplateIdFilter { get; set; }

}