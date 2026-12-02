# Quick Start: Using the Embedding Service

## Step 1: Configure Settings

Add to your `appsettings.json`:

```json
{
  "Embedding": {
    "Provider": "openai",
    "OpenAI": {
      "Model": "text-embedding-3-small"
    }
  }
}
```

## Step 2: Inject the Service

```csharp
public class MyService
{
    private readonly IEmbeddingService _embeddingService;

    public MyService(IEmbeddingService embeddingService)
    {
        _embeddingService = embeddingService;
    }
}
```

## Step 3: Generate Embeddings

### Option A: Generate Just the Vector

```csharp
var text = "This is my knowledge chunk text";
float[] embedding = await _embeddingService.GenerateEmbeddingAsync(text);
// Returns: float array of 1536 dimensions
```

### Option B: Calculate and Save for Single Chunk

```csharp
// User clicks "Calculate Embedding" button on chunk UI
var updatedChunk = await knowledgeChunksAppService.CalculateEmbeddingAsync(
    new EntityDto<int> { Id = chunkId }
);
// Returns: Updated chunk with embedding stored in database
```

### Option C: Batch Calculate for Dataset

```csharp
// Calculate embeddings for entire dataset
var result = await knowledgeChunksAppService.CalculateEmbeddingsForDatasetAsync(
    new CalculateEmbeddingsRequest
    {
        DatasetId = new Guid("..."),
        SkipExisting = true  // Skip chunks that already have embeddings
    }
);

// Check results
if (result.Success)
{
    Console.WriteLine($"? All {result.SuccessCount} embeddings calculated successfully");
}
else
{
    Console.WriteLine($"? {result.FailureCount} chunks failed");
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"  - {error}");
    }
}
```

## Step 4: Access Embeddings

Once stored, access vectors from knowledge chunks:

```csharp
var chunk = await _knowledgeChunkRepository.GetAsync(chunkId);

if (chunk.EmbeddingVector != null && chunk.EmbeddingVector.Length > 0)
{
    // Vector is ready to use
    float[] vector = chunk.EmbeddingVector;
    
    // Example: Find similarity with another vector
    double similarity = CalculateCosineSimilarity(vector, otherVector);
}
```

## Step 5: Use for Similarity Search

```csharp
public float CalculateCosineSimilarity(float[] vectorA, float[] vectorB)
{
    if (vectorA.Length != vectorB.Length)
        throw new ArgumentException("Vectors must have same dimension");

    float dotProduct = 0;
    float magnitudeA = 0;
    float magnitudeB = 0;

    for (int i = 0; i < vectorA.Length; i++)
    {
        dotProduct += vectorA[i] * vectorB[i];
        magnitudeA += vectorA[i] * vectorA[i];
        magnitudeB += vectorB[i] * vectorB[i];
    }

    return dotProduct / ((float)Math.Sqrt(magnitudeA) * (float)Math.Sqrt(magnitudeB));
}
```

## Common Scenarios

### Scenario 1: User Uploads New Document
1. Document is split into chunks
2. Each chunk is stored in database (without embedding)
3. User clicks "Index with AI" button
4. System calls `CalculateEmbeddingsForDatasetAsync()`
5. Embeddings are calculated and stored
6. Document is now searchable by semantic similarity

### Scenario 2: Manual Embedding for Single Item
1. User creates/edits a knowledge chunk
2. User clicks "Generate Embedding" button
3. Frontend calls `CalculateEmbeddingAsync()`
4. System displays updated chunk with confirmation
5. Embedding is now stored and ready for search

### Scenario 3: Bulk Indexing (Future - Background Jobs)
1. User uploads 1000 document pages
2. Pages are automatically split into chunks
3. Background job processes embeddings every 100 chunks
4. Progress is tracked and user is notified when complete
5. All chunks are searchable without blocking UI

## API Endpoints

### Calculate Single Embedding
```
POST /api/app/knowledgeChunks/{id}/calculate-embedding
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "knowledgeChunk": {
    "id": 123,
    "chunkText": "...",
    "embeddingVector": [0.123, -0.456, ...],
    "lastIndexedAt": "2024-01-15T10:30:00Z"
  },
  "datasetName": "My Dataset"
}
```

### Batch Calculate for Dataset
```
POST /api/app/knowledgeChunks/calculate-embeddings-for-dataset
Authorization: Bearer {token}
Content-Type: application/json

{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "skipExisting": true
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "totalProcessed": 150,
  "successCount": 148,
  "failureCount": 2,
  "message": "Embedding calculation completed. Processed: 150, Successful: 148, Failed: 2.",
  "errors": ["Chunk 45: Network timeout", "Chunk 102: Text too long"]
}
```

## Troubleshooting

### Error: "OpenAI API key is not configured"
- Check `appsettings.json` has `AI:OpenAI:ApiKey`
- Ensure key starts with `sk-`
- Verify secret is not committed to repo

### Error: "Failed to parse embedding response"
- Check OpenAI API status
- Verify model name is correct (default: `text-embedding-3-small`)
- Check network connectivity

### Error: "API rate limit exceeded"
- Service adds 100ms delay between requests
- For large batches, consider splitting into smaller datasets
- Contact OpenAI about increasing rate limits

### Error: "Text cannot be empty for embedding generation"
- Ensure knowledge chunk has non-empty `ChunkText`
- Check text is not just whitespace

## Performance Tips

1. **Batch Processing:** Use `CalculateEmbeddingsForDatasetAsync()` instead of individual calls
2. **Skip Existing:** Set `SkipExisting = true` to avoid recalculating existing embeddings
3. **Schedule:** Run bulk calculations during off-peak hours
4. **Monitor:** Track API costs and success rates
5. **Retry:** Implement retry logic for transient failures

## Testing

### Mock Embeddings (for development)
```json
{
  "Embedding": {
    "Provider": "openai"
  }
}
```

The mock provider generates deterministic embeddings from text hash for testing without API calls.

### Integration Testing
```csharp
[Fact]
public async Task ShouldCalculateEmbeddingForChunk()
{
    // Arrange
    var chunk = new KnowledgeChunk 
    { 
        ChunkText = "Test knowledge chunk",
        DatasetId = Guid.NewGuid()
    };
    await _repository.InsertAsync(chunk);

    // Act
    var embedding = await _embeddingService.GenerateEmbeddingAsync(chunk.ChunkText);

    // Assert
    Assert.NotNull(embedding);
    Assert.Equal(1536, embedding.Length);  // OpenAI embedding dimension
}
```

## Next Steps

1. ? Service is implemented and ready to use
2. ?? Add API controller endpoints if needed
3. ?? Add UI buttons for embedding calculation
4. ?? Implement semantic search using embeddings
5. ?? Add monitoring/logging for embedding operations
6. ?? Consider background jobs for bulk operations
