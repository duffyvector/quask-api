using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllAgentTopicVersionsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public int? MaxVersionFilter { get; set; }
    public int? MinVersionFilter { get; set; }
    public string FlowDefinitionFilter { get; set; }

    public int? TopicVersionStatusFilter { get; set; }

    public DateTime? MaxPublishedDtmFilter { get; set; }
    public DateTime? MinPublishedDtmFilter { get; set; }

    public string AgentTopicTopicNameFilter { get; set; }

    public string DatasetNameFilter { get; set; }

    public string UserNameFilter { get; set; }

}