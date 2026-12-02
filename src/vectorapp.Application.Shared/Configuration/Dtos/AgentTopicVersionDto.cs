using vectorapp.Configuration;

using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class AgentTopicVersionDto : EntityDto<Guid>
{
    public int Version { get; set; }

    public string FlowDefinition { get; set; }

    public TopicVersionStatusEnum TopicVersionStatus { get; set; }

    public DateTime PublishedDtm { get; set; }

    public Guid? AgentTopicId { get; set; }

    public Guid? DatasetId { get; set; }

    public long? PublishedUserId { get; set; }

}