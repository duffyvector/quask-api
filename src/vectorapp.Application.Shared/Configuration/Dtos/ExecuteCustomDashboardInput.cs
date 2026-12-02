using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Runs SQL against the prompt's dataset, then passes the result set into the dashboard agent.
/// </summary>
public class ExecuteCustomDashboardInput
{
    [Required]
    public Guid PromptId { get; set; }

    [Required]
    [StringLength(8192)]
    public string UserPrompt { get; set; }
}
