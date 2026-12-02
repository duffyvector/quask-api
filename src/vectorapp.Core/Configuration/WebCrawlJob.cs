using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Configuration;

/// <summary>
/// Tracks web crawl jobs for auditing and monitoring
/// </summary>
[Table("WebCrawlJobs")]
public class WebCrawlJob : Entity<Guid>, ICreationAudited, IMayHaveTenant
{
    public int? TenantId { get; set; }

    /// <summary>
    /// ID of the dataset being crawled
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// Base URL that was crawled
    /// </summary>
    [Required]
    public string BaseUrl { get; set; }

    /// <summary>
    /// Status of the crawl job (Queued, Running, Completed, Failed)
    /// </summary>
    public WebCrawlJobStatus Status { get; set; }

    /// <summary>
    /// Start time of the crawl
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// Completion time of the crawl
    /// </summary>
    public DateTime? CompletionTime { get; set; }

    /// <summary>
    /// Total duration in milliseconds
    /// </summary>
    public long? DurationMilliseconds { get; set; }

    /// <summary>
    /// Total pages crawled
    /// </summary>
    public int PagesAttempted { get; set; }

    /// <summary>
    /// Successfully crawled pages (status 200)
    /// </summary>
    public int PagesSucceeded { get; set; }

    /// <summary>
    /// Failed pages
    /// </summary>
    public int PagesFailed { get; set; }

    /// <summary>
    /// Knowledge chunks created
    /// </summary>
    public int ChunksCreated { get; set; }

    /// <summary>
    /// Knowledge chunks updated
    /// </summary>
    public int ChunksUpdated { get; set; }

    /// <summary>
    /// Whether existing chunks were cleared before crawl
    /// </summary>
    public bool ClearedExistingChunks { get; set; }

    /// <summary>
    /// Whether embeddings were calculated after crawl
    /// </summary>
    public bool CalculatedEmbeddings { get; set; }

    /// <summary>
    /// Error message if job failed
    /// </summary>
    [StringLength(2000)]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Summary of the crawl results
    /// </summary>
    [StringLength(1000)]
    public string Summary { get; set; }

    /// <summary>
    /// User ID who initiated the crawl
    /// </summary>
    public long? UserId { get; set; }

    /// <summary>
    /// Navigation property for auditing
    /// </summary>
    public long? CreatorUserId { get; set; }

    /// <summary>
    /// Creation date
    /// </summary>
    public DateTime CreationTime { get; set; }

    /// <summary>
    /// Collection of audited pages
    /// </summary>
    public virtual ICollection<WebCrawlPageAudit> PageAudits { get; set; } = new List<WebCrawlPageAudit>();
}

/// <summary>
/// Audit trail for individual pages crawled in a job
/// </summary>
[Table("WebCrawlPageAudits")]
public class WebCrawlPageAudit : Entity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    /// <summary>
    /// Reference to the parent crawl job
    /// </summary>
    public Guid WebCrawlJobId { get; set; }

    /// <summary>
    /// The URL that was crawled
    /// </summary>
    [Required]
    [StringLength(2000)]
    public string PageUrl { get; set; }

    /// <summary>
    /// HTTP status code from the crawl attempt
    /// </summary>
    public int? HttpStatusCode { get; set; }

    /// <summary>
    /// Whether the page was successfully crawled
    /// </summary>
    public bool IsSuccessful { get; set; }

    /// <summary>
    /// Number of chunks created from this page
    /// </summary>
    public int ChunksCreated { get; set; }

    /// <summary>
    /// Number of chunks updated for this page
    /// </summary>
    public int ChunksUpdated { get; set; }

    /// <summary>
    /// Error message if crawl failed
    /// </summary>
    [StringLength(1000)]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Duration to crawl this page (milliseconds)
    /// </summary>
    public long? DurationMilliseconds { get; set; }

    /// <summary>
    /// Page title extracted from HTML
    /// </summary>
    [StringLength(500)]
    public string PageTitle { get; set; }

    /// <summary>
    /// Character count of content extracted
    /// </summary>
    public int ContentLength { get; set; }

    /// <summary>
    /// Creation/crawl timestamp
    /// </summary>
    public DateTime CreationTime { get; set; }

    /// <summary>
    /// Navigation property to parent job
    /// </summary>
    public virtual WebCrawlJob WebCrawlJob { get; set; }
}

/// <summary>
/// Enumeration for crawl job status
/// </summary>
public enum WebCrawlJobStatus
{
    /// <summary>
    /// Job is waiting to be executed
    /// </summary>
    Queued = 0,

    /// <summary>
    /// Job is currently running
    /// </summary>
    Running = 1,

    /// <summary>
    /// Job completed successfully
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Job failed with errors
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Job was cancelled
    /// </summary>
    Cancelled = 4
}

