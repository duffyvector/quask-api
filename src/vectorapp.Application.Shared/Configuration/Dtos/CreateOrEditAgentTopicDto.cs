using vectorapp.Configuration;

using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditAgentTopicDto : EntityDto<Guid?>
{

    [StringLength(AgentTopicConsts.MaxTopicNameLength, MinimumLength = AgentTopicConsts.MinTopicNameLength)]
    public string TopicName { get; set; }

    public string IntentDescription { get; set; }

    public AgentHandlerTypeEnum AgentHandlerType { get; set; }

    public int Priority { get; set; }

    public bool IsEnabled { get; set; }

    public string RagScoptTags { get; set; }

    public Guid? DatasetId { get; set; }

}