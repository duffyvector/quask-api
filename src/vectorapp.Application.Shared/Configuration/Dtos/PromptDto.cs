using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class PromptDto : EntityDto<Guid>
{
    public string UserPrompt { get; set; }
    public string Command { get; set; }

    /// <summary>
    /// Serialized payload (e.g. JSON) for persisted custom dashboard HTML/CSS/JS from Ask AI / Custom Dashboard flows.
    /// </summary>
    public string ResultSet { get; set; }

    public Guid? DatasetId { get; set; }

    public Guid? ContactId { get; set; }

}