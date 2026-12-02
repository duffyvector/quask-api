using System;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Persists generated dashboard markup for a prompt so users can reopen it without re-querying the AI.
/// </summary>
public class SaveCustomDashboardContentInput
{
    public Guid PromptId { get; set; }

    public string Html { get; set; }

    public string Css { get; set; }

    public string Javascript { get; set; }

    /// <summary>Optional: the user question that produced this dashboard (for audit / display).</summary>
    public string SourceUserPrompt { get; set; }
}
