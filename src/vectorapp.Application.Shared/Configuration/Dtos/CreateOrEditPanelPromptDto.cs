using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditPanelPromptDto : EntityDto<Guid?>
{

    public Guid? PromptId { get; set; }

    public Guid? PanelId { get; set; }

}