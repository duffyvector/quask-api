using System;
using System.Collections.Generic;
using vectorapp.Dto;

namespace vectorapp.Configuration.Dtos;

public class GetPromptForViewDto
{
    public PromptDto Prompt { get; set; }

    public string DatasetName { get; set; }

    public string ContactDisplayName { get; set; }

    public DateTime? CreationTime { get; set; }

    public List<ProvidedImageDto> Images { get; set; } = new();

}