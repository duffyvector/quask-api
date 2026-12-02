using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Request DTO for report generation endpoint
/// </summary>
public class GenerateReportInput
{
    /// <summary>
    /// The ID of the dataset configured for Report agent
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// Array of context name-value pairs to be merged into the system prompt and email
    /// Example: { "ProjectName": "Q4 Report", "Year": "2024", "Department": "Sales" }
    /// </summary>
    public Dictionary<string, string> ContextArray { get; set; }
}

/// <summary>
/// Response DTO for report generation endpoint
/// </summary>
public class GenerateReportOutput
{
    /// <summary>
    /// Whether the report generation job was successfully enqueued
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Message describing the result
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// The job ID for tracking (optional, can be used for status checks)
    /// </summary>
    public string JobId { get; set; }
}
