using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetAgentTopicVersionForEditOutput
{
    public CreateOrEditAgentTopicVersionDto AgentTopicVersion { get; set; }

    public string AgentTopicTopicName { get; set; }

    public string DatasetName { get; set; }

    public string UserName { get; set; }

}