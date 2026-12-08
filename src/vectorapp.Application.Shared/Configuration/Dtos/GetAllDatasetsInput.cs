using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllDatasetsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string SystemPromptFilter { get; set; }

    public string AgentTypeFilter { get; set; }

    public bool? IsActiveFilter { get; set; }   
    public bool? IsHiddenFilter { get; set; }
}