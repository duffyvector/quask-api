using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetPanelPromptForEditOutput
{
    public CreateOrEditPanelPromptDto PanelPrompt { get; set; }

    public string PromptUserPrompt { get; set; }

    public string PanelHeader { get; set; }

}