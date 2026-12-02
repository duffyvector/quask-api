using System;

namespace vectorapp.Configuration;

/// <summary>
/// Arguments for the WebCrawl background job
/// Serializable for passing through background job queue
/// </summary>
public class WebCrawlBackgroundJobArgs
{
    /// <summary>
    /// ID of the crawl job record for tracking
    /// </summary>
    public Guid CrawlJobId { get; set; }

    /// <summary>
    /// ID of the dataset to crawl
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// Base URL to start crawling from (override config if provided)
    /// </summary>
    public string BaseUrlOverride { get; set; }

    /// <summary>
    /// Whether to clear existing chunks before crawl
    /// </summary>
    public bool ClearExistingChunks { get; set; }

    /// <summary>
    /// Whether to calculate embeddings after crawl
    /// </summary>
    public bool CalculateEmbeddingsAfter { get; set; }

    /// <summary>
    /// User ID who initiated the request (for auditing)
    /// </summary>
    public long? UserId { get; set; }

    /// <summary>
    /// Tenant ID for multi-tenancy
    /// </summary>
    public int? TenantId { get; set; }
}
