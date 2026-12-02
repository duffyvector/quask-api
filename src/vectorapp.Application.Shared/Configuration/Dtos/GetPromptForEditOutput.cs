using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetPromptForEditOutput
{
    public CreateOrEditPromptDto Prompt { get; set; }

    public string DatasetName { get; set; }

}