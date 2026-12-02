using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration;

/// <summary>
/// Service interface for crawling websites and managing WebChat knowledge bases
/// </summary>
public interface IWebCrawlAppService : IApplicationService
{
    /// <summary>
    /// Crawls a website and creates/updates knowledge chunks
    /// </summary>
    Task<CrawlWebsiteResponse> CrawlWebsiteAsync(CrawlWebsiteRequest request);

    /// <summary>
    /// Gets the status of a crawl job by ID
    /// </summary>
    Task<WebCrawlJobStatusDto> GetCrawlJobStatusAsync(Guid jobId);

    /// <summary>
    /// Gets detailed page audit information for a crawl job
    /// </summary>
    Task<List<WebCrawlPageAuditDto>> GetCrawlJobPageDetailsAsync(Guid jobId);

    /// <summary>
    /// Gets recent crawl jobs for a dataset
    /// </summary>
    Task<List<WebCrawlJobStatusDto>> GetRecentCrawlJobsAsync(Guid datasetId, int limit = 10);

    /// <summary>
    /// Gets the WebChat configuration for a dataset
    /// </summary>
    Task<WebChatAgentConfiguration> GetWebChatConfigurationAsync(Guid datasetId);

    /// <summary>
    /// Updates the WebChat configuration for a dataset
    /// </summary>
    Task UpdateWebChatConfigurationAsync(Guid datasetId, WebChatAgentConfiguration configuration);
}
