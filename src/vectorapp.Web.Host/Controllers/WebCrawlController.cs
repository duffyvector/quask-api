using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Authorization;
using vectorapp.Configuration;
using vectorapp.Configuration.Dtos;
using WebChatAgentConfig = vectorapp.Configuration.Dtos.WebChatAgentConfiguration;

namespace vectorapp.Web.Controllers;

/// <summary>
/// API controller for website crawling and WebChat knowledge base management
/// </summary>
[AbpMvcAuthorize(AppPermissions.Pages_Datasets)]
[Route("api/[controller]")]
[ApiController]
public class WebCrawlController : vectorappControllerBase
{
    private readonly IWebCrawlAppService _webCrawlAppService;

    public WebCrawlController(IWebCrawlAppService webCrawlAppService)
    {
        _webCrawlAppService = webCrawlAppService;
    }

    /// <summary>
    /// Crawls a website and creates/updates knowledge chunks for a WebChat dataset
    /// </summary>
    /// <param name="request">The crawl request containing dataset ID and options</param>
    /// <returns>Crawl result with statistics</returns>
    [HttpPost("crawl")]
    [AbpMvcAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public async Task<CrawlWebsiteResponse> CrawlWebsite([FromBody] CrawlWebsiteRequest request)
    {
        return await _webCrawlAppService.CrawlWebsiteAsync(request);
    }

    /// <summary>
    /// Gets the status of a crawl job
    /// </summary>
    /// <param name="jobId">The ID of the crawl job</param>
    /// <returns>Job status information</returns>
    [HttpGet("job/{jobId}")]
    public async Task<WebCrawlJobStatusDto> GetJobStatus(Guid jobId)
    {
        return await _webCrawlAppService.GetCrawlJobStatusAsync(jobId);
    }

    /// <summary>
    /// Gets detailed page audit information for a crawl job
    /// </summary>
    /// <param name="jobId">The ID of the crawl job</param>
    /// <returns>List of page audit records</returns>
    [HttpGet("job/{jobId}/pages")]
    public async Task<List<WebCrawlPageAuditDto>> GetJobPages(Guid jobId)
    {
        return await _webCrawlAppService.GetCrawlJobPageDetailsAsync(jobId);
    }

    /// <summary>
    /// Gets recent crawl jobs for a dataset
    /// </summary>
    /// <param name="datasetId">The ID of the dataset</param>
    /// <param name="limit">Maximum number of jobs to return (default: 10)</param>
    /// <returns>List of recent crawl jobs</returns>
    [HttpGet("dataset/{datasetId}/jobs")]
    public async Task<List<WebCrawlJobStatusDto>> GetDatasetJobs(Guid datasetId, [FromQuery] int limit = 10)
    {
        return await _webCrawlAppService.GetRecentCrawlJobsAsync(datasetId, limit);
    }

    /// <summary>
    /// Gets the WebChat configuration for a dataset
    /// </summary>
    /// <param name="datasetId">Dataset ID</param>
    /// <returns>WebChat agent configuration</returns>
    [HttpGet("configuration/{datasetId}")]
    public async Task<WebChatAgentConfig> GetConfiguration(Guid datasetId)
    {
        return await _webCrawlAppService.GetWebChatConfigurationAsync(datasetId);
    }

    /// <summary>
    /// Updates the WebChat configuration for a dataset
    /// </summary>
    /// <param name="datasetId">Dataset ID</param>
    /// <param name="configuration">New configuration</param>
    [HttpPut("configuration/{datasetId}")]
    [AbpMvcAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public async Task UpdateConfiguration(Guid datasetId, [FromBody] WebChatAgentConfig configuration)
    {
        await _webCrawlAppService.UpdateWebChatConfigurationAsync(datasetId, configuration);
    }
}
