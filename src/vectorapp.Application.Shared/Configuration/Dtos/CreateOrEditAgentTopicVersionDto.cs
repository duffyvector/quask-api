using vectorapp.Configuration;

using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditAgentTopicVersionDto : EntityDto<Guid?>
{

    public int Version { get; set; }

    public string FlowDefinition { get; set; }

    public TopicVersionStatusEnum TopicVersionStatus { get; set; }

    public DateTime PublishedDtm { get; set; }

    public Guid? AgentTopicId { get; set; }

    public Guid? DatasetId { get; set; }

    public long? PublishedUserId { get; set; }

}