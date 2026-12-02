using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class PanelPromptDto : EntityDto<Guid>
{

    public Guid? PromptId { get; set; }

    public Guid? PanelId { get; set; }

}