using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllPanelPromptsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string PromptUserPromptFilter { get; set; }

    public string PanelHeaderFilter { get; set; }

    public Guid? PanelIdFilter { get; set; }

}