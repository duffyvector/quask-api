using System;

namespace vectorapp.Configuration.Dtos;

public class GetPromptForViewDto
{
    public PromptDto Prompt { get; set; }

    public string DatasetName { get; set; }

    public DateTime? CreationTime { get; set; }

}