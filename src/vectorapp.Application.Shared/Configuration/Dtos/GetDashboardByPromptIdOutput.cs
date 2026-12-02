using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Output DTO for retrieving a generated dashboard by its prompt ID
/// </summary>
public class GetDashboardByPromptIdOutput
{
    public Guid DashboardId { get; set; }
    public string DashboardName { get; set; }
    public string HtmlContent { get; set; }
    public string PreviewUrl { get; set; }
    public string DataEndpoint { get; set; }
    public List<DashboardComponentDto> Components { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string UserPrompt { get; set; }
}
