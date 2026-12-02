using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllAgentTopicsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string TopicNameFilter { get; set; }

    public string IntentDescriptionFilter { get; set; }

    public int? AgentHandlerTypeFilter { get; set; }

    public int? MaxPriorityFilter { get; set; }
    public int? MinPriorityFilter { get; set; }
    public int? IsEnabledFilter { get; set; }

    public string RagScoptTagsFilter { get; set; }

    public string DatasetNameFilter { get; set; }

}