using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetAgentTopicForEditOutput
{
    public CreateOrEditAgentTopicDto AgentTopic { get; set; }

    public string DatasetName { get; set; }

}