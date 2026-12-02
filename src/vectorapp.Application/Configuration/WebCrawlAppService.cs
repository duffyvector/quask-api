using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using Castle.Core.Logging;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Chat;
using vectorapp.Chat.Dtos;
using vectorapp.Configuration.Dtos;
using vectorapp.Enums;
using WebChatConfig = vectorapp.Configuration.Dtos.WebChatAgentConfiguration;
using WebCrawlConfigClass = vectorapp.Configuration.Dtos.WebCrawlConfig;
using ChunkConfigClass = vectorapp.Configuration.Dtos.ChunkingConfig;
using RetrievalConfigClass = vectorapp.Configuration.Dtos.RetrievalConfig;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Datasets)]
public class WebCrawlAppService : vectorappAppServiceBase, IWebCrawlAppService, ITransientDependency
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    private readonly IRepository<WebCrawlJob, Guid> _crawlJobRepository;
    private readonly IRepository<WebCrawlPageAudit, Guid> _pageAuditRepository;
    private readonly IWebCrawlerService _webCrawlerService;
    private readonly ITextChunkingService _textChunkingService;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;
    private readonly IBackgroundJobManager _backgroundJobManager;

    public WebCrawlAppService(
        IRepository<Dataset, Guid> datasetRepository,
        IRepository<KnowledgeChunk> knowledgeChunkRepository,
        IRepository<WebCrawlJob, Guid> crawlJobRepository,
        IRepository<WebCrawlPageAudit, Guid> pageAuditRepository,
        IWebCrawlerService webCrawlerService,
        ITextChunkingService textChunkingService,
        IKnowledgeChunksAppService knowledgeChunksAppService,
        IBackgroundJobManager backgroundJobManager)
    {
        _datasetRepository = datasetRepository;
        _knowledgeChunkRepository = knowledgeChunkRepository;
        _crawlJobRepository = crawlJobRepository;
        _pageAuditRepository = pageAuditRepository;
        _webCrawlerService = webCrawlerService;
        _textChunkingService = textChunkingService;
        _knowledgeChunksAppService = knowledgeChunksAppService;
        _backgroundJobManager = backgroundJobManager;
    }

    /// <summary>
    /// Queues a website crawl as a background job (returns immediately to UI)
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public async Task<CrawlWebsiteResponse> CrawlWebsiteAsync(CrawlWebsiteRequest request)
    {
        if (request == null)
            throw new UserFriendlyException("Request is required.");

        if (request.DatasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        try
        {
            Logger.Info($"Queuing website crawl for dataset {request.DatasetId}");

            // Step 1: Get dataset and validate
            var dataset = await _datasetRepository.FirstOrDefaultAsync(request.DatasetId);
            if (dataset == null)
                throw new UserFriendlyException("Dataset not found.");

            if (dataset.AgentType != "WebChat")
                throw new UserFriendlyException("This dataset is not configured as a WebChat agent.");

            // Step 2: Parse configuration
            var config = ParseWebChatConfiguration(dataset.AgentConfiguration);
            if (config?.Web == null)
                throw new UserFriendlyException("WebChat configuration is not properly configured.");

            // Use override if provided
            var baseUrl = request.BaseUrlOverride ?? config.Web.BaseUrl;
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new UserFriendlyException("Base URL is required in configuration or request.");

            // Step 3: Create crawl job record for auditing
            var crawlJob = new WebCrawlJob
            {
                Id = Guid.NewGuid(),
                DatasetId = request.DatasetId,
                BaseUrl = baseUrl,
                Status = WebCrawlJobStatus.Queued,
                ClearedExistingChunks = request.ClearExistingChunks,
                CalculatedEmbeddings = request.CalculateEmbeddingsAfter,
                UserId = AbpSession.UserId,
                CreatorUserId = AbpSession.UserId,
                CreationTime = DateTime.UtcNow,
                TenantId = AbpSession.TenantId
            };

            await _crawlJobRepository.InsertAsync(crawlJob);

            Logger.Info($"Created crawl job record {crawlJob.Id} for dataset {request.DatasetId}");

            // Step 4: Queue background job
            var jobArgs = new WebCrawlBackgroundJobArgs
            {
                CrawlJobId = crawlJob.Id,
                DatasetId = request.DatasetId,
                BaseUrlOverride = request.BaseUrlOverride,
                ClearExistingChunks = request.ClearExistingChunks,
                CalculateEmbeddingsAfter = request.CalculateEmbeddingsAfter,
                UserId = AbpSession.UserId,
                TenantId = AbpSession.TenantId
            };

            // Queue the background job (will execute asynchronously)
            await _backgroundJobManager.EnqueueAsync<WebCrawlBackgroundJob, WebCrawlBackgroundJobArgs>(jobArgs);

            Logger.Info($"Queued background job for crawl job {crawlJob.Id}");

            // Return immediately to UI
            var response = new CrawlWebsiteResponse
            {
                Success = true,
                Message = $"Web crawl job queued successfully. Job ID: {crawlJob.Id}. " +
                         "The crawl will run in the background and may take several minutes. " +
                         "You can check the status using the job ID.",
                PagesCrawled = 0,  // Will be populated when job completes
                ChunksCreated = 0,
                ChunksUpdated = 0,
                CrawledUrls = new List<string>(),
                Warnings = new List<string>(),
                Errors = new List<string>(),
                Duration = TimeSpan.Zero
            };

            return response;
        }
        catch (UserFriendlyException ex)
        {
            Logger.Warn($"User-friendly error queuing web crawl: {ex.Message}");
            return new CrawlWebsiteResponse
            {
                Success = false,
                Message = ex.Message,
                Errors = new List<string> { ex.Message }
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Error queuing website crawl: {ex.Message}", ex);
            return new CrawlWebsiteResponse
            {
                Success = false,
                Message = $"An error occurred: {ex.Message}",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    /// <summary>
    /// Gets the WebChat configuration for a dataset
    /// </summary>
    public async Task<WebChatConfig> GetWebChatConfigurationAsync(Guid datasetId)
    {
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
            throw new UserFriendlyException("Dataset not found.");

        if (dataset.AgentType != "WebChat")
            throw new UserFriendlyException("This dataset is not a WebChat agent.");

        return ParseWebChatConfiguration(dataset.AgentConfiguration);
    }

    /// <summary>
    /// Gets the status of a crawl job
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets)]
    public async Task<WebCrawlJobStatusDto> GetCrawlJobStatusAsync(Guid jobId)
    {
        var job = await _crawlJobRepository.FirstOrDefaultAsync(jobId);
        if (job == null)
            throw new UserFriendlyException("Crawl job not found.");

        return new WebCrawlJobStatusDto
        {
            JobId = job.Id,
            DatasetId = job.DatasetId,
            BaseUrl = job.BaseUrl,
            Status = job.Status.ToString(),
            StartTime = job.StartTime,
            CompletionTime = job.CompletionTime,
            DurationMilliseconds = job.DurationMilliseconds,
            PagesAttempted = job.PagesAttempted,
            PagesSucceeded = job.PagesSucceeded,
            PagesFailed = job.PagesFailed,
            ChunksCreated = job.ChunksCreated,
            ChunksUpdated = job.ChunksUpdated,
            Summary = job.Summary,
            ErrorMessage = job.ErrorMessage,
            CreationTime = job.CreationTime
        };
    }

    /// <summary>
    /// Gets detailed page audit trail for a crawl job
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets)]
    public async Task<List<WebCrawlPageAuditDto>> GetCrawlJobPageDetailsAsync(Guid jobId)
    {
        var pageAudits = await _pageAuditRepository.GetAll()
            .Where(p => p.WebCrawlJobId == jobId)
            .OrderByDescending(p => p.IsSuccessful)
            .ThenBy(p => p.PageUrl)
            .ToListAsync();

        return pageAudits.Select(p => new WebCrawlPageAuditDto
        {
            PageUrl = p.PageUrl,
            HttpStatusCode = p.HttpStatusCode,
            IsSuccessful = p.IsSuccessful,
            ChunksCreated = p.ChunksCreated,
            ChunksUpdated = p.ChunksUpdated,
            ErrorMessage = p.ErrorMessage,
            DurationMilliseconds = p.DurationMilliseconds,
            PageTitle = p.PageTitle,
            ContentLength = p.ContentLength,
            CreationTime = p.CreationTime
        }).ToList();
    }

    /// <summary>
    /// Gets recent crawl jobs for a dataset
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets)]
    public async Task<List<WebCrawlJobStatusDto>> GetRecentCrawlJobsAsync(Guid datasetId, int limit = 10)
    {
        var jobs = await _crawlJobRepository.GetAll()
            .Where(j => j.DatasetId == datasetId)
            .OrderByDescending(j => j.CreationTime)
            .Take(limit)
            .ToListAsync();

        return jobs.Select(j => new WebCrawlJobStatusDto
        {
            JobId = j.Id,
            DatasetId = j.DatasetId,
            BaseUrl = j.BaseUrl,
            Status = j.Status.ToString(),
            StartTime = j.StartTime,
            CompletionTime = j.CompletionTime,
            DurationMilliseconds = j.DurationMilliseconds,
            PagesAttempted = j.PagesAttempted,
            PagesSucceeded = j.PagesSucceeded,
            PagesFailed = j.PagesFailed,
            ChunksCreated = j.ChunksCreated,
            ChunksUpdated = j.ChunksUpdated,
            Summary = j.Summary,
            ErrorMessage = j.ErrorMessage,
            CreationTime = j.CreationTime
        }).ToList();
    }

    /// <summary>
    /// Updates the WebChat configuration for a dataset
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public async Task UpdateWebChatConfigurationAsync(Guid datasetId, WebChatConfig configuration)
    {
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
            throw new UserFriendlyException("Dataset not found.");

        if (dataset.AgentType != "WebChat")
            throw new UserFriendlyException("This dataset is not a WebChat agent.");

        // Validate configuration
        if (configuration?.Web == null)
            throw new UserFriendlyException("Web configuration is required.");

        if (string.IsNullOrWhiteSpace(configuration.Web.BaseUrl))
            throw new UserFriendlyException("Base URL is required.");

        // Serialize to JSON
        dataset.AgentConfiguration = JsonSerializer.Serialize(configuration, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await _datasetRepository.UpdateAsync(dataset);

        Logger.Info($"Updated WebChat configuration for dataset {datasetId}");
    }

    /// <summary>
    /// Parses WebChat configuration from JSON string
    /// </summary>
    private WebChatConfig ParseWebChatConfiguration(string configJson)
    {
        if (string.IsNullOrWhiteSpace(configJson))
        {
            // Return default configuration
            return new WebChatConfig
            {
                Web = new WebCrawlConfigClass(),
                Chunking = new ChunkConfigClass(),
                Retrieval = new RetrievalConfigClass()
            };
        }

        try
        {
            return JsonSerializer.Deserialize<WebChatConfig>(configJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            Logger.Warn($"Failed to parse WebChat configuration: {configJson}");
            return new WebChatConfig
            {
                Web = new WebCrawlConfigClass(),
                Chunking = new ChunkConfigClass(),
                Retrieval = new RetrievalConfigClass()
            };
        }
    }

    /// <summary>
    /// Estimates token count (roughly 4 characters per token)
    /// </summary>
    private int EstimateTokenCount(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        // Rough estimate: 1 token ? 4 characters
        return (int)Math.Ceiling(text.Length / 4.0);
    }

    /// <summary>
    /// Extracts chunk index from metadata string
    /// Metadata format: "chunk_X|source:...|position:..."
    /// </summary>
    private int ExtractChunkIndex(string metadata)
    {
        try
        {
            if (string.IsNullOrEmpty(metadata))
                return 0;

            // Extract chunk index from format: "chunk_X|..."
            var chunkPart = metadata.Split('|')[0]; // Get "chunk_X"
            if (chunkPart.StartsWith("chunk_"))
            {
                var indexStr = chunkPart.Substring(6); // Remove "chunk_" prefix
                if (int.TryParse(indexStr, out var index))
                    return index;
            }

            return 0;
        }
        catch
        {
            return 0; // Default to 0 if parsing fails
        }
    }
}
