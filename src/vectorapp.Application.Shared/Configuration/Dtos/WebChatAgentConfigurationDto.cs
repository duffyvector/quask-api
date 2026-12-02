using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Configuration for web crawling when agent type is WebChat
/// </summary>
public class WebChatAgentConfiguration
{
    /// <summary>
    /// Web crawling configuration
    /// </summary>
    public WebCrawlConfig Web { get; set; }

    /// <summary>
    /// Text chunking configuration
    /// </summary>
    public ChunkingConfig Chunking { get; set; }

    /// <summary>
    /// Retrieval configuration
    /// </summary>
    public RetrievalConfig Retrieval { get; set; }
}

/// <summary>
/// Web crawling settings
/// </summary>
public class WebCrawlConfig
{
    /// <summary>
    /// Base URL to start crawling from
    /// </summary>
    public string BaseUrl { get; set; }

    /// <summary>
    /// List of allowed host domains (e.g., ["example.com", "www.example.com"])
    /// </summary>
    public List<string> AllowedHosts { get; set; } = new();

    /// <summary>
    /// URL patterns to allow (regex)
    /// </summary>
    public List<string> AllowPatterns { get; set; } = new();

    /// <summary>
    /// URL patterns to deny (regex)
    /// </summary>
    public List<string> DenyPatterns { get; set; } = new();

    /// <summary>
    /// Maximum number of pages to crawl
    /// </summary>
    public int MaxPages { get; set; } = 100;

    /// <summary>
    /// Maximum crawl depth (0 = only base URL, 1 = first level links, etc.)
    /// </summary>
    public int MaxDepth { get; set; } = 3;

    /// <summary>
    /// Whether to respect robots.txt
    /// </summary>
    public bool RespectRobotsTxt { get; set; } = true;

    /// <summary>
    /// Whether to use sitemap.xml for crawling
    /// </summary>
    public bool UseSitemaps { get; set; } = true;

    /// <summary>
    /// User agent string for requests
    /// </summary>
    public string UserAgent { get; set; } = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";
}

/// <summary>
/// Text chunking configuration
/// </summary>
public class ChunkingConfig
{
    /// <summary>
    /// Maximum characters per chunk
    /// </summary>
    public int MaxChars { get; set; } = 1000;

    /// <summary>
    /// Number of overlapping characters between chunks for context preservation
    /// </summary>
    public int OverlapChars { get; set; } = 100;
}

/// <summary>
/// Retrieval configuration for vector search
/// </summary>
public class RetrievalConfig
{
    /// <summary>
    /// Top K results to return from vector search
    /// </summary>
    public int TopK { get; set; } = 5;
}
