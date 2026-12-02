using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// DTO for web crawl job status information
/// </summary>
public class WebCrawlJobStatusDto
{
    public Guid JobId { get; set; }

    public Guid DatasetId { get; set; }

    public string BaseUrl { get; set; }

    /// <summary>
    /// Job status: Queued, Running, Completed, Failed, Cancelled
    /// </summary>
    public string Status { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? CompletionTime { get; set; }

    /// <summary>
    /// Duration in milliseconds
    /// </summary>
    public long? DurationMilliseconds { get; set; }

    public int PagesAttempted { get; set; }

    public int PagesSucceeded { get; set; }

    public int PagesFailed { get; set; }

    public int ChunksCreated { get; set; }

    public int ChunksUpdated { get; set; }

    /// <summary>
    /// Formatted duration string for display
    /// </summary>
    public string FormattedDuration
    {
        get
        {
            if (!DurationMilliseconds.HasValue)
                return "N/A";

            var duration = TimeSpan.FromMilliseconds(DurationMilliseconds.Value);
            if (duration.TotalHours >= 1)
                return $"{duration.Hours}h {duration.Minutes}m {duration.Seconds}s";
            if (duration.TotalMinutes >= 1)
                return $"{duration.Minutes}m {duration.Seconds}s";
            return $"{duration.Seconds}s";
        }
    }

    public string Summary { get; set; }

    public string ErrorMessage { get; set; }

    public DateTime CreationTime { get; set; }

    /// <summary>
    /// Success percentage for display
    /// </summary>
    public double SuccessPercentage
    {
        get
        {
            if (PagesAttempted == 0)
                return 0;

            return Math.Round((double)PagesSucceeded / PagesAttempted * 100, 1);
        }
    }
}

/// <summary>
/// DTO for individual page audit information
/// </summary>
public class WebCrawlPageAuditDto
{
    public string PageUrl { get; set; }

    public int? HttpStatusCode { get; set; }

    public bool IsSuccessful { get; set; }

    public int ChunksCreated { get; set; }

    public int ChunksUpdated { get; set; }

    public string ErrorMessage { get; set; }

    public long? DurationMilliseconds { get; set; }

    public string PageTitle { get; set; }

    public int ContentLength { get; set; }

    public DateTime CreationTime { get; set; }

    /// <summary>
    /// Formatted duration string for display
    /// </summary>
    public string FormattedDuration
    {
        get
        {
            if (!DurationMilliseconds.HasValue)
                return "N/A";

            var duration = TimeSpan.FromMilliseconds(DurationMilliseconds.Value);
            if (duration.TotalSeconds >= 1)
                return $"{duration.TotalSeconds:F1}s";
            return $"{duration.TotalMilliseconds:F0}ms";
        }
    }
}
