using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Runtime.Session;
using Castle.Core.Logging;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Chat;
using vectorapp.Chat.Dtos;
using vectorapp.Configuration.Dtos;
using vectorapp.Enums;
using WebCrawlConfigClass = vectorapp.Configuration.Dtos.WebCrawlConfig;
using ChunkConfigClass = vectorapp.Configuration.Dtos.ChunkingConfig;
using RetrievalConfigClass = vectorapp.Configuration.Dtos.RetrievalConfig;

namespace vectorapp.Configuration;

/// <summary>
/// Background job for performing long-running web crawls
/// This prevents the UI from blocking while crawling large websites
/// </summary>
public class WebCrawlBackgroundJob : AsyncBackgroundJob<WebCrawlBackgroundJobArgs>, ITransientDependency
{
    private readonly IRepository<WebCrawlJob, Guid> _crawlJobRepository;
    private readonly IRepository<WebCrawlPageAudit, Guid> _pageAuditRepository;
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    private readonly IWebCrawlerService _webCrawlerService;
    private readonly ITextChunkingService _textChunkingService;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public WebCrawlBackgroundJob(
        IRepository<WebCrawlJob, Guid> crawlJobRepository,
        IRepository<WebCrawlPageAudit, Guid> pageAuditRepository,
        IRepository<Dataset, Guid> datasetRepository,
        IRepository<KnowledgeChunk> knowledgeChunkRepository,
        IWebCrawlerService webCrawlerService,
        ITextChunkingService textChunkingService,
        IKnowledgeChunksAppService knowledgeChunksAppService,
        IUnitOfWorkManager unitOfWorkManager)
    {
        UnitOfWorkManager = unitOfWorkManager;
        _crawlJobRepository = crawlJobRepository;
        _pageAuditRepository = pageAuditRepository;
        _datasetRepository = datasetRepository;
        _knowledgeChunkRepository = knowledgeChunkRepository;
        _webCrawlerService = webCrawlerService;
        _textChunkingService = textChunkingService;
        _knowledgeChunksAppService = knowledgeChunksAppService;
    }

    /// <summary>
    /// Executes the web crawl background job
    /// </summary>
    public override async Task ExecuteAsync(WebCrawlBackgroundJobArgs args)
    {
        if (args == null)
            throw new ArgumentNullException(nameof(args));

        var jobStopwatch = Stopwatch.StartNew();

        try
        {
            Logger.Info($"[ExecuteAsync] Starting web crawl background job {args.CrawlJobId} (Tenant: {args.TenantId})");

            // Execute within a unit of work with proper tenant context
            await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
            {
                // Set tenant ID for multi-tenancy support
                using (UnitOfWorkManager.Current?.SetTenantId(args.TenantId))
                {
                    Logger.Info($"[ExecuteAsync] Tenant context set to {args.TenantId}");

                    // Get the crawl job
                    Logger.Info($"[ExecuteAsync] Fetching WebCrawlJob {args.CrawlJobId}...");
                    var crawlJob = await _crawlJobRepository.GetAsync(args.CrawlJobId);

                    if (crawlJob == null)
                    {
                        Logger.Error($"[ExecuteAsync] WebCrawlJob {args.CrawlJobId} not found in database!");
                        throw new Exception($"WebCrawlJob {args.CrawlJobId} not found");
                    }

                    Logger.Info($"[ExecuteAsync] Found WebCrawlJob {args.CrawlJobId}, updating status to Running");
                    crawlJob.Status = WebCrawlJobStatus.Running;
                    crawlJob.StartTime = DateTime.UtcNow;
                    await _crawlJobRepository.UpdateAsync(crawlJob);

                    try
                    {
                        Logger.Info($"[ExecuteAsync] Starting actual crawl for {args.CrawlJobId}");

                        // Perform the actual crawl
                        await PerformCrawlAsync(args, crawlJob);

                        // Mark as completed
                        crawlJob.Status = WebCrawlJobStatus.Completed;
                        jobStopwatch.Stop();
                        crawlJob.DurationMilliseconds = jobStopwatch.ElapsedMilliseconds;
                        crawlJob.CompletionTime = DateTime.UtcNow;
                        crawlJob.Summary = GenerateSummary(crawlJob);

                        Logger.Info($"[ExecuteAsync] Web crawl job {args.CrawlJobId} completed successfully in {jobStopwatch.ElapsedMilliseconds}ms");
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"[ExecuteAsync] Web crawl job {args.CrawlJobId} failed: {ex.Message}", ex);

                        crawlJob.Status = WebCrawlJobStatus.Failed;
                        crawlJob.ErrorMessage = ex.Message;
                        jobStopwatch.Stop();
                        crawlJob.DurationMilliseconds = jobStopwatch.ElapsedMilliseconds;
                        crawlJob.CompletionTime = DateTime.UtcNow;
                        crawlJob.Summary = $"Failed: {ex.Message}";
                    }

                    Logger.Info($"[ExecuteAsync] Saving final crawl job status for {args.CrawlJobId}...");
                    await _crawlJobRepository.UpdateAsync(crawlJob);
                }
            });

            Logger.Info($"[ExecuteAsync] Completed background job execution for {args.CrawlJobId}");
        }
        catch (Exception ex)
        {
            Logger.Error($"[ExecuteAsync] Unhandled error in web crawl background job {args.CrawlJobId}: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Performs the actual web crawl and tracks pages
    /// </summary>
    private async Task PerformCrawlAsync(WebCrawlBackgroundJobArgs args, WebCrawlJob crawlJob)
    {
        // Get dataset and validate
        var dataset = await _datasetRepository.FirstOrDefaultAsync(args.DatasetId);
        if (dataset == null)
            throw new Exception("Dataset not found.");

        if (dataset.AgentType != "WebChat")
            throw new Exception("This dataset is not configured as a WebChat agent.");

        // Parse configuration
        var config = ParseWebChatConfiguration(dataset.AgentConfiguration);
        if (config?.Web == null)
            throw new Exception("WebChat configuration is not properly configured.");

        // Use override if provided
        var baseUrl = args.BaseUrlOverride ?? config.Web.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new Exception("Base URL is required in configuration or request.");

        // Update job with base URL
        crawlJob.BaseUrl = baseUrl;

        // Clear existing chunks if requested
        if (args.ClearExistingChunks)
        {
            Logger.Info($"Clearing existing knowledge chunks from {baseUrl} for dataset {args.DatasetId}");

            var chunksToDelete = await _knowledgeChunkRepository.GetAll()
                .Where(k => k.DatasetId == args.DatasetId &&
                            k.SourceType == KnowledgeSourceType.WebCrawl &&
                            k.Source == baseUrl)
                .ToListAsync();

            Logger.Info($"Found {chunksToDelete.Count} chunks to delete from {baseUrl}");

            foreach (var chunk in chunksToDelete)
            {
                await _knowledgeChunkRepository.DeleteAsync(chunk);
            }

            crawlJob.ClearedExistingChunks = true;
        }

        // Crawl website
        Logger.Info($"Crawling website: {baseUrl}");
        var crawledPages = await _webCrawlerService.CrawlWebsiteAsync(baseUrl, config.Web);

        crawlJob.PagesAttempted = crawledPages.Count;

        // Process each page and create audit trail
        var chunkCount = 0;
        var updateCount = 0;

        foreach (var page in crawledPages)
        {
            var pageStopwatch = Stopwatch.StartNew();
            var pageAudit = new WebCrawlPageAudit
            {
                Id = Guid.NewGuid(),
                WebCrawlJobId = args.CrawlJobId,
                PageUrl = page.Url,
                HttpStatusCode = page.StatusCode,
                IsSuccessful = page.StatusCode == 200 && !string.IsNullOrWhiteSpace(page.Content),
                PageTitle = page.Title,
                ContentLength = page.Content?.Length ?? 0,
                CreationTime = DateTime.UtcNow,
                TenantId = args.TenantId
            };

            try
            {
                if (page.StatusCode != 200 || string.IsNullOrWhiteSpace(page.Content))
                {
                    if (!string.IsNullOrEmpty(page.ErrorMessage))
                        pageAudit.ErrorMessage = page.ErrorMessage;

                    crawlJob.PagesFailed++;
                    pageStopwatch.Stop();
                    pageAudit.DurationMilliseconds = pageStopwatch.ElapsedMilliseconds;
                    await _pageAuditRepository.InsertAsync(pageAudit);
                    continue;
                }

                crawlJob.PagesSucceeded++;

                // Chunk the text
                var textChunks = _textChunkingService.ChunkText(
                    page.Content,
                    page.Url,
                    config.Chunking ?? new ChunkingConfig()
                );

                foreach (var (text, metadata) in textChunks)
                {
                    try
                    {
                        var chunkIndex = ExtractChunkIndex(metadata);

                        var existingChunk = await _knowledgeChunkRepository.FirstOrDefaultAsync(k =>
                            k.DatasetId == args.DatasetId &&
                            k.Source == page.Url &&
                            k.ChunkIndex == chunkIndex
                        );

                        if (existingChunk != null)
                        {
                            bool textChanged = existingChunk.ChunkText != text;
                            existingChunk.ChunkText = text;
                            existingChunk.LastIndexedAt = DateTime.UtcNow;
                            existingChunk.TokenCount = EstimateTokenCount(text);

                            await _knowledgeChunkRepository.UpdateAsync(existingChunk);
                            updateCount++;
                            pageAudit.ChunksUpdated++;

                            if (textChanged)
                                Logger.Debug($"Updated chunk from {page.Url} (index {chunkIndex}) - content changed");
                        }
                        else
                        {
                            var knowledgeChunk = new KnowledgeChunk
                            {
                                DatasetId = args.DatasetId,
                                ChunkText = text,
                                ChunkIndex = chunkIndex,
                                Source = page.Url,
                                SourceType = KnowledgeSourceType.WebCrawl,
                                TokenCount = EstimateTokenCount(text),
                                LastIndexedAt = DateTime.UtcNow,
                                Inactive = false,
                                TenantId = args.TenantId
                            };

                            knowledgeChunk.UpdateTextHash();

                            await _knowledgeChunkRepository.InsertAsync(knowledgeChunk);
                            chunkCount++;
                            pageAudit.ChunksCreated++;
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn($"Failed to create chunk from {page.Url}: {ex.Message}");
                    }
                }

                pageStopwatch.Stop();
                pageAudit.DurationMilliseconds = pageStopwatch.ElapsedMilliseconds;
                await _pageAuditRepository.InsertAsync(pageAudit);
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to process page {page.Url}: {ex.Message}");
                pageAudit.IsSuccessful = false;
                pageAudit.ErrorMessage = ex.Message;
                pageStopwatch.Stop();
                pageAudit.DurationMilliseconds = pageStopwatch.ElapsedMilliseconds;
                await _pageAuditRepository.InsertAsync(pageAudit);
            }
        }

        crawlJob.ChunksCreated = chunkCount;
        crawlJob.ChunksUpdated = updateCount;

        Logger.Info($"Created {chunkCount} new chunks and updated {updateCount} existing chunks");

        // Calculate embeddings if requested
        if (args.CalculateEmbeddingsAfter)
        {
            Logger.Info("Calculating embeddings for new/updated chunks...");
            try
            {
                await _knowledgeChunksAppService.CalculateEmbeddingsForDatasetAsync(
                    new CalculateEmbeddingsRequest
                    {
                        DatasetId = args.DatasetId,
                        SkipExisting = true
                    }
                );
                crawlJob.CalculatedEmbeddings = true;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to calculate embeddings: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Generates a summary of the crawl results
    /// </summary>
    private string GenerateSummary(WebCrawlJob job)
    {
        return $"Crawled {job.PagesSucceeded}/{job.PagesAttempted} pages. " +
               $"Created {job.ChunksCreated} chunks, updated {job.ChunksUpdated} chunks. " +
               $"Duration: {job.DurationMilliseconds}ms";
    }

    private vectorapp.Configuration.Dtos.WebChatAgentConfiguration ParseWebChatConfiguration(string configJson)
    {
        if (string.IsNullOrWhiteSpace(configJson))
        {
            return new vectorapp.Configuration.Dtos.WebChatAgentConfiguration
            {
                Web = new WebCrawlConfigClass(),
                Chunking = new ChunkConfigClass(),
                Retrieval = new RetrievalConfigClass()
            };
        }

        try
        {
            return JsonSerializer.Deserialize<vectorapp.Configuration.Dtos.WebChatAgentConfiguration>(configJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            Logger.Warn($"Failed to parse WebChat configuration: {configJson}");
            return new vectorapp.Configuration.Dtos.WebChatAgentConfiguration
            {
                Web = new WebCrawlConfigClass(),
                Chunking = new ChunkConfigClass(),
                Retrieval = new RetrievalConfigClass()
            };
        }
    }

    private int EstimateTokenCount(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        return (int)Math.Ceiling(text.Length / 4.0);
    }

    private int ExtractChunkIndex(string metadata)
    {
        try
        {
            if (string.IsNullOrEmpty(metadata))
                return 0;

            var chunkPart = metadata.Split('|')[0];
            if (chunkPart.StartsWith("chunk_"))
            {
                var indexStr = chunkPart.Substring(6);
                if (int.TryParse(indexStr, out var index))
                    return index;
            }

            return 0;
        }
        catch
        {
            return 0;
        }
    }
}
