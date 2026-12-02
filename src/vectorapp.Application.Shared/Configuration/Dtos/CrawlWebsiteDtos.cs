using System;
using System.Collections.Generic;
using vectorapp.Chat.Dtos;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Request to crawl a website and update knowledge chunks
/// </summary>
public class CrawlWebsiteRequest
{
    /// <summary>
    /// Dataset ID that contains the WebChat agent configuration
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// Optional: Override the base URL from configuration
    /// </summary>
    public string BaseUrlOverride { get; set; }

    /// <summary>
    /// If true, delete existing knowledge chunks before crawling
    /// </summary>
    public bool ClearExistingChunks { get; set; } = false;

    /// <summary>
    /// If true, automatically calculate embeddings after crawling
    /// </summary>
    public bool CalculateEmbeddingsAfter { get; set; } = true;
}

/// <summary>
/// Response from website crawl operation
/// </summary>
public class CrawlWebsiteResponse
{
    /// <summary>
    /// Whether the crawl was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Human-readable status message
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Total number of pages crawled
    /// </summary>
    public int PagesCrawled { get; set; }

    /// <summary>
    /// Total number of knowledge chunks created
    /// </summary>
    public int ChunksCreated { get; set; }

    /// <summary>
    /// Total number of chunks updated
    /// </summary>
    public int ChunksUpdated { get; set; }

    /// <summary>
    /// Any errors encountered during crawling
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Warnings (non-fatal issues)
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Duration of the crawl operation
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// List of URLs that were crawled
    /// </summary>
    public List<string> CrawledUrls { get; set; } = new();

    /// <summary>
    /// Result from embedding calculation if requested
    /// </summary>
    public CalculateEmbeddingsResponse EmbeddingResult { get; set; }
}

/// <summary>
/// Information about a crawled page
/// </summary>
public class CrawledPageInfo
{
    /// <summary>
    /// URL of the page
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// Page title from meta tags or H1
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Extracted text content
    /// </summary>
    public string Content { get; set; }

    /// <summary>
    /// HTTP status code
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// Number of chunks created from this page
    /// </summary>
    public int ChunksCreated { get; set; }

    /// <summary>
    /// Any error message if crawling this page failed
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Original HTML document (not serialized, used internally for link extraction)
    /// Internal use only - not exposed in API responses
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    [Newtonsoft.Json.JsonIgnore]
    public object HtmlDocument { get; set; }
}
