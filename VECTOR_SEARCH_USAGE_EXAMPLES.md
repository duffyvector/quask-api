# Vector Search - Complete Usage Examples

## Quick Start Examples

### Example 1: Generate Embedding for Single Chunk

```csharp
// In your controller or service
[HttpPost]
[Route("test/generate-embedding")]
public async Task GenerateEmbeddingExample(int chunkId)
{
    var result = await _knowledgeChunksAppService.CalculateEmbeddingAsync(
        new EntityDto<int> { Id = chunkId }
    );
    
    // Result contains the updated chunk with embedding
    Console.WriteLine($"Embedding calculated. Vector size: {result.KnowledgeChunk.EmbeddingVector?.Length ?? 0}");
}
```

### Example 2: Batch Generate Embeddings for Dataset

```csharp
[HttpPost]
[Route("test/generate-dataset-embeddings")]
public async Task GenerateDatasetEmbeddingsExample(Guid datasetId)
{
    var request = new CalculateEmbeddingsRequest
    {
        DatasetId = datasetId,
        SkipExisting = true  // Only calculate for chunks without embeddings
    };

    var result = await _knowledgeChunksAppService.CalculateEmbeddingsForDatasetAsync(request);

    Console.WriteLine($"Processing Complete:");
    Console.WriteLine($"  Total Processed: {result.TotalProcessed}");
    Console.WriteLine($"  Success: {result.SuccessCount}");
    Console.WriteLine($"  Failed: {result.FailureCount}");
    Console.WriteLine($"  Message: {result.Message}");

    if (result.Errors?.Count > 0)
    {
        Console.WriteLine($"  Errors: {string.Join(", ", result.Errors)}");
    }
}
```

### Example 3: Simple Vector Search

```csharp
[HttpPost]
[Route("test/search")]
public async Task<List<KnowledgeChunkDto>> SearchExample(Guid datasetId)
{
    var searchText = "How do I configure embeddings?";
    
    var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: searchText,
        datasetId: datasetId,
        topK: 5,
        similarityThreshold: 0.6f
    );

    Console.WriteLine($"Found {results.Count} relevant chunks:");
    foreach (var chunk in results)
    {
        Console.WriteLine($"  - {chunk.ChunkText.Substring(0, 100)}...");
    }

    return results;
}
```

### Example 4: Advanced Search with Custom Thresholds

```csharp
[HttpPost]
[Route("test/advanced-search")]
public async Task<List<KnowledgeChunkDto>> AdvancedSearchExample(Guid datasetId)
{
    // Strict search - only very relevant results
    var strictResults = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: "embeddings",
        datasetId: datasetId,
        topK: 3,
        similarityThreshold: 0.8f  // Very strict
    );

    // Lenient search - more results even if less relevant
    var lenientResults = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: "embeddings",
        datasetId: datasetId,
        topK: 10,
        similarityThreshold: 0.5f  // More lenient
    );

    Console.WriteLine($"Strict search (threshold 0.8): {strictResults.Count} results");
    Console.WriteLine($"Lenient search (threshold 0.5): {lenientResults.Count} results");

    return lenientResults;
}
```

### Example 5: Using Input DTO (API Style)

```csharp
[HttpPost]
[Route("test/search-with-input")]
public async Task<List<KnowledgeChunkDto>> SearchWithInputExample([FromBody] FindSimilarChunksInput input)
{
    Console.WriteLine($"Searching for: '{input.SearchText}'");
    Console.WriteLine($"Dataset: {input.DatasetId}");
    Console.WriteLine($"Top K: {input.TopK}");
    Console.WriteLine($"Threshold: {input.SimilarityThreshold}");

    var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);

    return results;
}
```

### Example 6: Building RAG Context

```csharp
[HttpPost]
[Route("test/build-rag-context")]
public async Task<string> BuildRagContextExample(Guid datasetId, string userQuestion)
{
    // Find similar chunks
    var similarChunks = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: userQuestion,
        datasetId: datasetId,
        topK: 5,
        similarityThreshold: 0.6f
    );

    // Build context from chunks
    var contextBuilder = new StringBuilder();
    contextBuilder.AppendLine("=== RELEVANT CONTEXT ===");
    
    for (int i = 0; i < similarChunks.Count; i++)
    {
        var chunk = similarChunks[i];
        contextBuilder.AppendLine($"[{i + 1}] {chunk.ChunkText}");
        contextBuilder.AppendLine();
    }

    contextBuilder.AppendLine("=== END CONTEXT ===");
    contextBuilder.AppendLine();
    contextBuilder.AppendLine($"USER QUESTION: {userQuestion}");

    var ragContext = contextBuilder.ToString();
    Console.WriteLine(ragContext);
    
    return ragContext;
}
```

### Example 7: Integration with Claude API

```csharp
[HttpPost]
[Route("test/rag-response")]
public async Task<string> GetRagResponseExample(Guid datasetId, string userQuestion)
{
    // Step 1: Find relevant chunks
    var similarChunks = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: userQuestion,
        datasetId: datasetId,
        topK: 5,
        similarityThreshold: 0.6f
    );

    // Step 2: Build augmented prompt
    var context = string.Join("\n\n", 
        similarChunks.Select(c => c.ChunkText)
    );

    var augmentedPrompt = $@"You are a helpful assistant. Use the following context to answer the user's question.

CONTEXT:
{context}

USER QUESTION:
{userQuestion}

Please provide a helpful answer based on the context above.";

    // Step 3: Call Claude API
    var response = await CallClaudeAsync(augmentedPrompt);
    
    Console.WriteLine($"AI Response: {response}");
    return response;
}

private async Task<string> CallClaudeAsync(string prompt)
{
    var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
    using var httpClient = new HttpClient();
    httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
    httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

    var requestPayload = new
    {
        model = "claude-haiku-4-5-20251001",
        max_tokens = 1024,
        messages = new[] { new { role = "user", content = prompt } }
    };

    var response = await httpClient.PostAsJsonAsync(
        "https://api.anthropic.com/v1/messages", 
        requestPayload
    );
    
    var responseContent = await response.Content.ReadAsStringAsync();
    var anthropicResponse = JsonSerializer.Deserialize<dynamic>(responseContent);
    return anthropicResponse["content"][0]["text"].ToString();
}
```

### Example 8: Error Handling

```csharp
[HttpPost]
[Route("test/search-with-error-handling")]
public async Task<SearchResult> SearchWithErrorHandlingExample(Guid datasetId, string searchText)
{
    try
    {
        // Validate inputs
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return new SearchResult 
            { 
                Success = false, 
                Message = "Search text cannot be empty" 
            };
        }

        if (datasetId == Guid.Empty)
        {
            return new SearchResult 
            { 
                Success = false, 
                Message = "Invalid dataset ID" 
            };
        }

        // Perform search
        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
            searchText: searchText,
            datasetId: datasetId,
            topK: 5,
            similarityThreshold: 0.6f
        );

        return new SearchResult
        {
            Success = true,
            ResultCount = results.Count,
            Results = results,
            Message = $"Found {results.Count} relevant chunks"
        };
    }
    catch (UserFriendlyException uex)
    {
        return new SearchResult
        {
            Success = false,
            Message = $"Search error: {uex.Message}"
        };
    }
    catch (Exception ex)
    {
        Logger.Error($"Unexpected error in search: {ex.Message}", ex);
        return new SearchResult
        {
            Success = false,
            Message = "An unexpected error occurred during search"
        };
    }
}

public class SearchResult
{
    public bool Success { get; set; }
    public int ResultCount { get; set; }
    public List<KnowledgeChunkDto> Results { get; set; }
    public string Message { get; set; }
}
```

### Example 9: Caching Search Results

```csharp
[HttpPost]
[Route("test/cached-search")]
public async Task<List<KnowledgeChunkDto>> CachedSearchExample(
    Guid datasetId, 
    string searchText,
    IMemoryCache memoryCache)
{
    var cacheKey = $"vector_search_{datasetId}_{searchText.GetHashCode()}";

    // Try cache first
    if (memoryCache.TryGetValue(cacheKey, out List<KnowledgeChunkDto> cachedResults))
    {
        Console.WriteLine("Returning cached results");
        return cachedResults;
    }

    // Not in cache - perform search
    Console.WriteLine("Performing fresh search");
    var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: searchText,
        datasetId: datasetId,
        topK: 5,
        similarityThreshold: 0.6f
    );

    // Cache for 1 hour
    memoryCache.Set(cacheKey, results, TimeSpan.FromHours(1));

    return results;
}
```

### Example 10: Performance Monitoring

```csharp
[HttpPost]
[Route("test/monitored-search")]
public async Task<SearchMetrics> MonitoredSearchExample(Guid datasetId, string searchText)
{
    var stopwatch = Stopwatch.StartNew();

    // Generate embedding for search text
    var embeddingStopwatch = Stopwatch.StartNew();
    var searchEmbedding = await _embeddingService.GenerateEmbeddingAsync(searchText);
    embeddingStopwatch.Stop();

    // Perform search
    var searchStopwatch = Stopwatch.StartNew();
    var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        searchText: searchText,
        datasetId: datasetId,
        topK: 5,
        similarityThreshold: 0.6f
    );
    searchStopwatch.Stop();

    stopwatch.Stop();

    return new SearchMetrics
    {
        TotalTime = stopwatch.ElapsedMilliseconds,
        EmbeddingGenerationTime = embeddingStopwatch.ElapsedMilliseconds,
        SearchTime = searchStopwatch.ElapsedMilliseconds,
        ResultCount = results.Count,
        ResultsPerSecond = (double)results.Count / (stopwatch.ElapsedMilliseconds / 1000.0)
    };
}

public class SearchMetrics
{
    public long TotalTime { get; set; }
    public long EmbeddingGenerationTime { get; set; }
    public long SearchTime { get; set; }
    public int ResultCount { get; set; }
    public double ResultsPerSecond { get; set; }
}
```

---

## HTTP Request Examples

### Search Chunks
```http
POST /api/knowledgeChunks/FindSimilarChunks HTTP/1.1
Host: localhost:21021
Authorization: Bearer {token}
Content-Type: application/json

{
  "searchText": "How do I configure embeddings?",
  "datasetId": "12345678-1234-1234-1234-123456789012",
  "topK": 5,
  "similarityThreshold": 0.6
}
```

### Calculate Single Embedding
```http
POST /api/knowledgeChunks/CalculateEmbedding/42 HTTP/1.1
Host: localhost:21021
Authorization: Bearer {token}
```

### Calculate Dataset Embeddings
```http
POST /api/knowledgeChunks/CalculateEmbeddingsForDataset HTTP/1.1
Host: localhost:21021
Authorization: Bearer {token}
Content-Type: application/json

{
  "datasetId": "12345678-1234-1234-1234-123456789012",
  "skipExisting": true
}
```

---

## Unit Test Examples

```csharp
[TestClass]
public class VectorSearchTests
{
    private IKnowledgeChunksAppService _knowledgeChunksAppService;
    private IEmbeddingService _embeddingService;

    [TestInitialize]
    public void Setup()
    {
        // Initialize services
    }

    [TestMethod]
    public async Task FindSimilarChunks_WithValidInput_ReturnsResults()
    {
        // Arrange
        var datasetId = Guid.NewGuid();
        var searchText = "embeddings";

        // Act
        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
            searchText, datasetId, 5, 0.6f
        );

        // Assert
        Assert.IsNotNull(results);
        Assert.IsTrue(results.Count <= 5);
    }

    [TestMethod]
    public async Task FindSimilarChunks_WithEmptyText_ThrowsException()
    {
        // Arrange
        var datasetId = Guid.NewGuid();

        // Act & Assert
        await Assert.ThrowsExceptionAsync<UserFriendlyException>(
            () => _knowledgeChunksAppService.FindSimilarChunksAsync(
                "", datasetId, 5, 0.6f
            )
        );
    }

    [TestMethod]
    public async Task CalculateEmbedding_WithValidChunk_UpdatesEmbedding()
    {
        // Arrange
        var chunkId = 1;

        // Act
        var result = await _knowledgeChunksAppService.CalculateEmbeddingAsync(
            new EntityDto<int> { Id = chunkId }
        );

        // Assert
        Assert.IsNotNull(result.KnowledgeChunk.EmbeddingVector);
        Assert.IsTrue(result.KnowledgeChunk.EmbeddingVector.Length > 0);
    }
}
```

---

## Summary

You now have a complete, production-ready vector search system! Use these examples to:
- Generate embeddings for your knowledge base
- Search for relevant content semantically
- Build RAG applications
- Integrate with AI models

?? Ready to build amazing things!
