# Embedding Service Implementation - Documentation

## Overview

A comprehensive embedding calculation service has been implemented for your knowledge chunks management system. This service allows you to calculate and store AI embeddings for knowledge chunks, supporting both manual per-item and batch operations.

## Components Created

### 1. **EmbeddingService** (`src\vectorapp.Application\Chat\EmbeddingService.cs`)

The core service that handles embedding generation and management.

**Features:**
- Supports multiple AI providers (OpenAI and Anthropic with OpenAI fallback)
- Single embedding generation with `GenerateEmbeddingAsync(text)`
- Per-chunk embedding calculation with `CalculateAndSaveEmbeddingAsync(chunkId)`
- Batch embedding calculation with `CalculateEmbeddingsForChunksAsync(chunkIds)`
- Vector normalization and mock embedding generation for testing
- Configurable through `appsettings.json`

**Configuration needed in `appsettings.json`:**
```json
{
  "Embedding": {
    "Provider": "openai", // or "anthropic"
    "OpenAI": {
      "Model": "text-embedding-3-small"
    },
    "Anthropic": {
      "FallbackToOpenAI": true
    }
  },
  "AI": {
    "OpenAI": {
      "ApiKey": "your-openai-key"
    },
    "Anthropic": {
      "ApiKey": "your-anthropic-key"
    }
  }
}
```

### 2. **Extended KnowledgeChunksAppService** (`src\vectorapp.Application\Chat\KnowledgeChunksAppService.cs`)

Added two new public methods for manual embedding operations:

#### **CalculateEmbeddingAsync**
- **Route:** `POST /api/app/knowledgeChunks/{id}/calculate-embedding`
- **Parameters:** Knowledge chunk ID
- **Returns:** Updated knowledge chunk with calculated embedding
- **Authorization:** `Pages_KnowledgeChunks_Edit`
- **Use Case:** Manual single-chunk embedding calculation from UI

#### **CalculateEmbeddingsForDatasetAsync**
- **Route:** `POST /api/app/knowledgeChunks/calculate-embeddings-for-dataset`
- **Parameters:** `CalculateEmbeddingsRequest`
  - `DatasetId` (required) - which dataset to process
  - `SkipExisting` (optional, default=true) - skip chunks that already have embeddings
- **Returns:** `CalculateEmbeddingsResponse` with operation statistics
- **Authorization:** `Pages_KnowledgeChunks_Edit`
- **Use Case:** Batch embedding calculation for entire datasets

### 3. **DTOs** (`src\vectorapp.Application.Shared\Chat\Dtos\CalculateEmbeddingsDto.cs`)

**CalculateEmbeddingsRequest:**
```csharp
public class CalculateEmbeddingsRequest
{
    public Guid DatasetId { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public bool SkipExisting { get; set; } = true;
}
```

**CalculateEmbeddingsResponse:**
```csharp
public class CalculateEmbeddingsResponse
{
    public bool Success { get; set; }
    public int TotalProcessed { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public string Message { get; set; }
    public List<string> Errors { get; set; } // Up to 5 most recent errors
}
```

## Usage Examples

### Manual Single Chunk Embedding (from UI button)

```csharp
// Call from client to calculate embedding for chunk with ID 123
POST /api/app/knowledgeChunks/123/calculate-embedding

// Response:
{
  "knowledgeChunk": {
    "id": 123,
    "chunkText": "...",
    "embeddingVector": [0.123, -0.456, ...],
    "lastIndexedAt": "2024-01-15T10:30:00Z",
    ...
  },
  "datasetName": "Product Knowledge"
}
```

### Batch Embedding Calculation (for dataset)

```csharp
// Calculate embeddings for all chunks in a dataset
POST /api/app/knowledgeChunks/calculate-embeddings-for-dataset
Content-Type: application/json

{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "skipExisting": true
}

// Response:
{
  "success": true,
  "totalProcessed": 250,
  "successCount": 248,
  "failureCount": 2,
  "message": "Embedding calculation completed. Processed: 250, Successful: 248, Failed: 2. First error: Chunk 45: API rate limit exceeded",
  "errors": [
    "Chunk 45: API rate limit exceeded",
    "Chunk 202: Network timeout"
  ]
}
```

## How It Works

### Single Chunk Flow (Manual)
1. User clicks "Calculate Embedding" button on knowledge chunk detail view
2. Frontend calls `CalculateEmbeddingAsync(chunkId)`
3. Service retrieves chunk from database
4. Calls `EmbeddingService.GenerateEmbeddingAsync()` with chunk text
5. EmbeddingService calls OpenAI Embeddings API
6. Returns 1536-dimensional vector
7. Vector is stored in `EmbeddingVector` column using VectorConverter
8. `LastIndexedAt` is updated to current UTC time
9. Updated chunk is returned and displayed in UI

### Batch Flow (Manual - Entire Dataset)
1. User initiates bulk embedding calculation for a dataset
2. System queries all chunks for that dataset
3. For each chunk (with 100ms delay between calls):
   - Generate embedding via OpenAI API
   - Store in database
   - Update `LastIndexedAt`
4. Returns summary with success/failure counts
5. Errors are logged but don't stop processing of other chunks

## Future Enhancement: Background Jobs

To extend this for Option 2 (Background Job Processing), you would:

1. Create a Hangfire/ABP Background Job:
```csharp
public class CalculateKnowledgeChunkEmbeddingsJob : BackgroundJob<CalculateEmbeddingsJobArgs>
{
    public override void Execute(CalculateEmbeddingsJobArgs args)
    {
        // Use IEmbeddingService to calculate embeddings
        // Runs asynchronously without blocking user
    }
}
```

2. Enqueue from controller:
```csharp
await BackgroundJobManager.EnqueueAsync<CalculateKnowledgeChunkEmbeddingsJob, CalculateEmbeddingsJobArgs>(args);
```

3. Call after bulk import completes:
```csharp
[AbpAuthorize]
public async Task FinalizeBulkImport(ImportJobDto jobDto)
{
    // ... existing import logic ...
    
    // Queue embedding calculation
    await BackgroundJobManager.EnqueueAsync<CalculateKnowledgeChunkEmbeddingsJob>(
        new CalculateEmbeddingsJobArgs { DatasetId = jobDto.DatasetId }
    );
}
```

## Configuration Requirements

**appsettings.json (Production example with OpenAI):**
```json
{
  "Embedding": {
    "Provider": "openai",
    "OpenAI": {
      "Model": "text-embedding-3-small"
    }
  },
  "AI": {
    "OpenAI": {
      "ApiKey": "sk-..."
    }
  }
}
```

**appsettings.testing.json (Testing with mock):**
```json
{
  "Embedding": {
    "Provider": "mock"
  }
}
```

## Performance Considerations

- **Rate Limiting:** 100ms delay between API calls to avoid hitting provider limits
- **Batch Size:** Chunks are processed one at a time to handle failures gracefully
- **Error Handling:** Individual chunk failures don't stop the entire batch
- **Vector Dimension:** OpenAI embeddings are 1536 dimensions, stored efficiently in VECTOR column

## Security & Permissions

- Embedding calculation is gated behind `Pages_KnowledgeChunks_Edit` permission
- Requires user authentication
- API keys are read from secure configuration (not committed to repo)
- Supports multi-tenant isolation via `TenantId`

## Next Steps

1. **Configure API Keys:**
   - Add OpenAI API key to appsettings.json or Azure Key Vault
   - Ensure `Embedding:Provider` is set correctly

2. **Test Manually:**
   - Calculate embedding for a single test chunk
   - Verify `EmbeddingVector` is populated correctly
   - Check `LastIndexedAt` timestamp

3. **Add UI Button:**
   - In knowledge chunks list/detail view
   - "Calculate Embedding" button for individual chunks
   - "Calculate All Embeddings" button for dataset

4. **Monitor Usage:**
   - Track embedding API costs
   - Monitor success/failure rates
   - Log calculations for audit trail

5. **Optional: Implement Background Jobs**
   - For bulk imports (Option 2 from earlier discussion)
   - For scheduled re-indexing
   - For async bulk operations
