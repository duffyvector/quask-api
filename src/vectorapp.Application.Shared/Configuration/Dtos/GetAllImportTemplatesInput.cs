using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllImportTemplatesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string DescriptionFilter { get; set; }

    public string FileTypeFilter { get; set; }

    public string TargetTableNameFilter { get; set; }

    public int? ActiveFilter { get; set; }

}