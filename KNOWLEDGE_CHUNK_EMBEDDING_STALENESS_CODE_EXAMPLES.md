# Knowledge Chunk Embedding Staleness - Code Examples

## Common Use Cases

### Use Case 1: Check if a Single Chunk's Embedding is Stale

**Scenario:** Admin UI shows a warning if the embedding is outdated

```csharp
// In controller or app service
public async Task<ChunkStatusDto> GetChunkStatusAsync(int chunkId)
{
    var chunk = await _knowledgeChunkRepository.GetAsync(chunkId);
    
    return new ChunkStatusDto
    {
        ChunkId = chunk.Id,
        ChunkText = chunk.ChunkText,
        IsEmbeddingStale = chunk.IsEmbeddingStale,
        TextHash = chunk.TextContentHash,
        HasEmbedding = chunk.EmbeddingVector != null && chunk.EmbeddingVector.Length > 0,
        LastIndexedAt = chunk.LastIndexedAt,
        StatusMessage = GetStatusMessage(chunk)
    };
}

private string GetStatusMessage(KnowledgeChunk chunk)
{
    if (chunk.EmbeddingVector == null || chunk.EmbeddingVector.Length == 0)
        return "No embedding - calculate first";
    
    if (chunk.IsEmbeddingStale)
        return "Text changed - recalculate embedding";
    
    return "Embedding is current ?";
}
```

---

### Use Case 2: Batch Check for Stale Embeddings

**Scenario:** Dashboard shows dataset health

```csharp
public async Task<EmbeddingHealthReportDto> GetDatasetHealthAsync(Guid datasetId)
{
    var stats = await _embeddingValidationService.GetEmbeddingStatisticsAsync(datasetId);
    
    var report = new EmbeddingHealthReportDto
    {
        DatasetId = datasetId,
        TotalChunks = stats.TotalChunks,
        EmbeddingCompletionPercentage = stats.EmbeddingCompletionPercentage,
        StaleEmbeddingsCount = stats.ChunksWithStaleEmbeddings,
        MissingEmbeddingsCount = stats.ChunksWithoutEmbeddings,
        HealthStatus = DetermineHealth(stats),
        RecommendedActions = GetRecommendations(stats)
    };
    
    return report;
}

private string DetermineHealth(EmbeddingStatisticsDto stats)
{
    var percentComplete = stats.EmbeddingCompletionPercentage;
    var percentStale = stats.TotalChunks == 0 ? 0 : 
        (stats.ChunksWithStaleEmbeddings * 100.0 / stats.TotalChunks);
    
    if (percentComplete < 50) return "?? Critical - Less than 50% embeddings";
    if (percentStale > 25) return "?? Warning - Over 25% stale";
    if (percentComplete == 100 && stats.ChunksWithStaleEmbeddings == 0) 
        return "?? Healthy";
    
    return "?? Needs attention";
}

private List<string> GetRecommendations(EmbeddingStatisticsDto stats)
{
    var recommendations = new List<string>();
    
    if (stats.ChunksWithoutEmbeddings > 0)
        recommendations.Add(
            $"Calculate embeddings for {stats.ChunksWithoutEmbeddings} chunks"
        );
    
    if (stats.ChunksWithStaleEmbeddings > 0)
        recommendations.Add(
            $"Recalculate {stats.ChunksWithStaleEmbeddings} stale embeddings"
        );
    
    return recommendations;
}
```

---

### Use Case 3: Auto-Detect Text Change on Edit

**Scenario:** User edits chunk, system logs the change

```csharp
[HttpPost("update-chunk")]
[AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
public async Task<IActionResult> UpdateChunk(UpdateChunkRequest request)
{
    try
    {
        var chunk = await _knowledgeChunkRepository.GetAsync(request.ChunkId);
        var originalText = chunk.ChunkText;
        var originalHash = chunk.TextContentHash;
        
        // The Update() method automatically detects text change
        var input = new CreateOrEditKnowledgeChunkDto
        {
            Id = chunk.Id,
            ChunkText = request.NewText,
            // ... other properties
        };
        
        await _knowledgeChunksAppService.CreateOrEdit(input);
        
        // Log the change
        Logger.Info(
            $"Chunk {chunk.Id} updated. " +
            $"Text changed: {originalText != request.NewText}. " +
            $"Hash updated: {originalHash != chunk.TextContentHash}"
        );
        
        // Notify user if embedding became stale
        if (originalText != request.NewText && chunk.EmbeddingVector != null)
        {
            return Ok(new
            {
                Message = "Chunk updated. Embedding is now stale - recalculate for best search results.",
                IsEmbeddingStale = true
            });
        }
        
        return Ok("Chunk updated successfully");
    }
    catch (Exception ex)
    {
        Logger.Error($"Error updating chunk: {ex.Message}");
        return BadRequest("Failed to update chunk");
    }
}
```

---

### Use Case 4: Bulk Recalculate Stale Embeddings

**Scenario:** Admin clicks "Recalculate All Stale Embeddings"

```csharp
[HttpPost("recalculate-stale-embeddings")]
[AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
public async Task<IActionResult> RecalculateStaleEmbeddings(Guid datasetId)
{
    try
    {
        Logger.Info($"Admin requested recalculation of stale embeddings for dataset {datasetId}");
        
        // Get current statistics
        var beforeStats = await _embeddingValidationService
            .GetEmbeddingStatisticsAsync(datasetId);
        
        Logger.Info(
            $"Before recalculation: {beforeStats.ChunksWithStaleEmbeddings} stale, " +
            $"{beforeStats.ChunksWithoutEmbeddings} missing"
        );
        
        // Recalculate
        var result = await _knowledgeChunksAppService
            .RecalculateStaleEmbeddingsAsync(datasetId);
        
        if (!result.Success)
        {
            Logger.Warn($"Recalculation had failures: {result.FailureCount}");
        }
        
        // Get updated statistics
        var afterStats = await _embeddingValidationService
            .GetEmbeddingStatisticsAsync(datasetId);
        
        Logger.Info(
            $"After recalculation: {afterStats.ChunksWithStaleEmbeddings} stale, " +
            $"{afterStats.ChunksWithoutEmbeddings} missing"
        );
        
        return Ok(new
        {
            Success = result.Success,
            RecalculatedCount = result.SuccessCount,
            FailedCount = result.FailureCount,
            BeforeStats = beforeStats,
            AfterStats = afterStats
        });
    }
    catch (Exception ex)
    {
        Logger.Error($"Error recalculating embeddings: {ex.Message}");
        return StatusCode(500, $"Recalculation failed: {ex.Message}");
    }
}
```

---

### Use Case 5: Monitor Embedding Health Over Time

**Scenario:** Track staleness in logs/metrics

```csharp
public class EmbeddingHealthMonitorService : ITransientDependency
{
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    private readonly IEmbeddingValidationService _embeddingValidationService;
    
    public async Task MonitorDatasetHealthAsync(Guid datasetId)
    {
        var stats = await _embeddingValidationService
            .GetEmbeddingStatisticsAsync(datasetId);
        
        // Log metrics
        var metrics = new
        {
            DatasetId = datasetId,
            TotalChunks = stats.TotalChunks,
            WithEmbeddings = stats.ChunksWithEmbeddings,
            StaleEmbeddings = stats.ChunksWithStaleEmbeddings,
            MissingEmbeddings = stats.ChunksWithoutEmbeddings,
            CompletionPercentage = stats.EmbeddingCompletionPercentage,
            Timestamp = DateTime.UtcNow
        };
        
        Logger.Info($"Embedding Health: {JsonSerializer.Serialize(metrics)}");
        
        // Could also send to metrics service (Prometheus, Application Insights, etc.)
        // await _metricsService.RecordAsync("embedding.stale", stats.ChunksWithStaleEmbeddings);
    }
}

// Usage: Call periodically from scheduled job or background worker
public class HealthCheckBackgroundJob : BackgroundJob
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly EmbeddingHealthMonitorService _healthMonitor;
    
    public override async Task Execute(JobExecutionContext context)
    {
        var datasets = await _datasetRepository.GetAllAsync();
        
        foreach (var dataset in datasets)
        {
            await _healthMonitor.MonitorDatasetHealthAsync(dataset.Id);
        }
    }
}
```

---

### Use Case 6: Create Chunk with Pre-Calculated Embedding

**Scenario:** User uploads chunk with embedding already calculated

```csharp
public async Task<CreateChunkWithEmbeddingDto> CreateChunkWithEmbeddingAsync(
    string text, 
    float[] embeddingVector,
    Guid datasetId)
{
    try
    {
        // Create chunk
        var chunk = new KnowledgeChunk
        {
            DatasetId = datasetId,
            ChunkText = text,
            EmbeddingVector = embeddingVector,
            SourceType = KnowledgeSourceType.Manual,
            Inactive = false,
            TenantId = AbpSession.TenantId
        };
        
        // Initialize hash - IMPORTANT: must do this to mark embedding as current
        chunk.UpdateTextHash();
        
        await _knowledgeChunkRepository.InsertAsync(chunk);
        
        return new CreateChunkWithEmbeddingDto
        {
            ChunkId = chunk.Id,
            IsEmbeddingCurrent = !chunk.IsEmbeddingStale,
            Message = "Chunk created with embedding"
        };
    }
    catch (Exception ex)
    {
        Logger.Error($"Failed to create chunk with embedding: {ex.Message}");
        throw;
    }
}
```

---

### Use Case 7: Filter Search Results to Only Use Current Embeddings

**Scenario:** Ensure RAG only uses up-to-date embeddings

```csharp
public async Task<List<KnowledgeChunkDto>> SearchWithCurrentEmbeddingsOnlyAsync(
    string searchText,
    Guid datasetId,
    int topK = 5)
{
    try
    {
        // Generate embedding for search text
        var searchEmbedding = await _embeddingService.GenerateEmbeddingAsync(searchText);
        
        // Get ONLY chunks with current embeddings
        var currentChunks = await _knowledgeChunkRepository.GetAll()
            .Where(k => k.DatasetId == datasetId && 
                       !k.Inactive &&
                       k.EmbeddingVector != null &&
                       k.EmbeddingVector.Length > 0)
            .ToListAsync();
        
        // Filter out stale ones (in-memory)
        currentChunks = currentChunks
            .Where(k => !k.IsEmbeddingStale)
            .ToList();
        
        if (currentChunks.Count == 0)
        {
            Logger.Warn($"No chunks with current embeddings in dataset {datasetId}");
            return new List<KnowledgeChunkDto>();
        }
        
        // Perform similarity search
        var results = currentChunks
            .Select(chunk => new
            {
                Chunk = chunk,
                Similarity = CosineSimilarity(searchEmbedding, chunk.EmbeddingVector)
            })
            .OrderByDescending(x => x.Similarity)
            .Take(topK)
            .Select(x => ObjectMapper.Map<KnowledgeChunkDto>(x.Chunk))
            .ToList();
        
        Logger.Info(
            $"Vector search found {results.Count} results from {currentChunks.Count} " +
            $"chunks with current embeddings"
        );
        
        return results;
    }
    catch (Exception ex)
    {
        Logger.Error($"Vector search failed: {ex.Message}");
        throw;
    }
}

private float CosineSimilarity(float[] vector1, float[] vector2)
{
    // ... implementation
}
```

---

### Use Case 8: Validate Embeddings After Web Crawl

**Scenario:** After crawl, show user which chunks need embeddings

```csharp
public async Task<CrawlResultWithEmbeddingStatusDto> CrawlAndCheckEmbeddingsAsync(
    string baseUrl,
    Guid datasetId)
{
    try
    {
        // Perform crawl
        var crawlRequest = new CrawlWebsiteRequest
        {
            BaseUrlOverride = baseUrl,
            DatasetId = datasetId,
            ClearExistingChunks = false,
            CalculateEmbeddingsAfter = false  // We'll handle this separately
        };
        
        var crawlResult = await _webCrawlAppService.CrawlWebsiteAsync(crawlRequest);
        
        // Check embedding status
        var stats = await _embeddingValidationService
            .GetEmbeddingStatisticsAsync(datasetId);
        
        var dto = new CrawlResultWithEmbeddingStatusDto
        {
            CrawlSuccess = crawlResult.Success,
            PagesCrawled = crawlResult.PagesCrawled,
            ChunksCreated = crawlResult.ChunksCreated,
            ChunksUpdated = crawlResult.ChunksUpdated,
            Message = crawlResult.Message,
            
            // Embedding status
            ChunksNeedingEmbeddings = stats.ChunksWithoutEmbeddings,
            ChunksWithStaleEmbeddings = stats.ChunksWithStaleEmbeddings,
            ChunksWithCurrentEmbeddings = stats.ChunksWithEmbeddings - stats.ChunksWithStaleEmbeddings,
            
            NextStep = GetNextStep(stats)
        };
        
        return dto;
    }
    catch (Exception ex)
    {
        Logger.Error($"Crawl failed: {ex.Message}");
        throw;
    }
}

private string GetNextStep(EmbeddingStatisticsDto stats)
{
    var total = stats.ChunksWithoutEmbeddings + stats.ChunksWithStaleEmbeddings;
    
    if (total == 0)
        return "All embeddings are current - RAG is ready";
    
    if (stats.ChunksWithoutEmbeddings > 0)
        return $"Calculate embeddings for {stats.ChunksWithoutEmbeddings} new chunks";
    
    if (stats.ChunksWithStaleEmbeddings > 0)
        return $"Recalculate embeddings for {stats.ChunksWithStaleEmbeddings} modified chunks";
    
    return "No action needed";
}
```

---

### Use Case 9: Detect and Alert on Staleness

**Scenario:** Alert user when they search with stale embeddings

```csharp
public async Task<SearchResultsWithAlertDto> SearchWithStaleAlertAsync(
    string searchText,
    Guid datasetId)
{
    try
    {
        var stats = await _embeddingValidationService
            .GetEmbeddingStatisticsAsync(datasetId);
        
        // Perform search
        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
            new FindSimilarChunksInput
            {
                SearchText = searchText,
                DatasetId = datasetId,
                TopK = 5,
                SimilarityThreshold = 0.6f
            }
        );
        
        var dto = new SearchResultsWithAlertDto
        {
            Results = results,
            StaleEmbeddingWarning = null
        };
        
        // Check if we have stale embeddings
        if (stats.ChunksWithStaleEmbeddings > 0)
        {
            var percentStale = (stats.ChunksWithStaleEmbeddings * 100.0) / stats.TotalChunks;
            
            if (percentStale > 20)
            {
                dto.StaleEmbeddingWarning = new
                {
                    Severity = "warning",
                    Message = $"?? {percentStale:F1}% of embeddings are stale. " +
                              $"Search results may be less accurate.",
                    RecommendedAction = "Recalculate stale embeddings for better results",
                    StaleCount = stats.ChunksWithStaleEmbeddings,
                    TotalCount = stats.TotalChunks
                };
            }
        }
        
        return dto;
    }
    catch (Exception ex)
    {
        Logger.Error($"Search failed: {ex.Message}");
        throw;
    }
}
```

---

### Use Case 10: Bulk Import with Hash Initialization

**Scenario:** CSV import initializes all hashes correctly

```csharp
public async Task ImportChunksFromCsvAsync(
    Stream csvStream,
    Guid datasetId)
{
    try
    {
        var chunks = ParseCsvStream(csvStream);
        var created = 0;
        
        foreach (var chunkData in chunks)
        {
            var chunk = new KnowledgeChunk
            {
                DatasetId = datasetId,
                ChunkText = chunkData.Text,
                Source = chunkData.Source,
                SourceType = KnowledgeSourceType.API,
                Inactive = false,
                TenantId = AbpSession.TenantId
            };
            
            // CRITICAL: Initialize hash for bulk import
            chunk.UpdateTextHash();
            
            await _knowledgeChunkRepository.InsertAsync(chunk);
            created++;
        }
        
        Logger.Info($"Imported {created} chunks. All hashes initialized.");
        
        // Show user next step
        Logger.Info("Next: Calculate embeddings for all imported chunks");
    }
    catch (Exception ex)
    {
        Logger.Error($"Import failed: {ex.Message}");
        throw;
    }
}

private List<ChunkData> ParseCsvStream(Stream stream)
{
    // CSV parsing logic
    // ...
}
```

---

## Summary of Code Patterns

| Pattern | Use When |
|---------|----------|
| `chunk.IsEmbeddingStale` | Check single chunk status |
| `GetEmbeddingStatisticsAsync()` | Dashboard/monitoring |
| `RecalculateStaleEmbeddingsAsync()` | Batch fix stale embeddings |
| `chunk.UpdateTextHash()` | Creating/updating chunks |
| `GetChunksWithStaleEmbeddingsAsync()` | Admin operations |
| `MarkEmbeddingAsStale/Current()` | Custom embedding logic |

