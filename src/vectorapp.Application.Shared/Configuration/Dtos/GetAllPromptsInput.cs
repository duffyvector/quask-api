using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllPromptsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string UserPromptFilter { get; set; }

    public Guid? DatasetIdFilter { get; set; }

    public Guid? ContactIdFilter { get; set; }

}