# Add Knowledge Chunks via API with Automatic Text Chunking

## Overview
Added a new API endpoint that allows users to add large amounts of text content directly via the API. The text is automatically chunked into smaller pieces based on configurable parameters, similar to the web crawler functionality.

## New Files Created

### 1. `src/vectorapp.Application.Shared/Chat/Dtos/AddTextAsKnowledgeChunksDto.cs`
Contains three main DTOs:

- **`AddTextAsKnowledgeChunksRequest`**: The input DTO with:
  - `DatasetId` (required): The dataset to add chunks to
  - `TextContent` (required): The raw text to be chunked
  - `Source` (optional): Source identifier (defaults to "Manual Entry")
  - `CalculateEmbeddingsAfter` (optional): Whether to calculate embeddings automatically
  - `CustomChunking` (optional): Custom chunking parameters to override defaults

- **`CustomChunkingConfig`**: Optional per-request chunking configuration:
  - `MaxChars`: Maximum characters per chunk
  - `OverlapChars`: Overlap characters between chunks for context

- **`AddTextAsKnowledgeChunksResponse`**: The output DTO with:
  - `Success`: Operation status
  - `ChunksCreated`: Number of chunks created
  - `Message`: Summary message
  - `Errors`: List of any errors that occurred
  - `EmbeddingResult`: Embedding calculation results if requested
  - `Duration`: Time taken for the operation

## Implementation Details

### New Method in `KnowledgeChunksAppService`

```csharp
[AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Create)]
public async Task<AddTextAsKnowledgeChunksResponse> AddTextAsKnowledgeChunksAsync(
    AddTextAsKnowledgeChunksRequest request)
```

**Flow:**
1. Validates request parameters
2. Retrieves the target dataset
3. Gets chunking configuration from the dataset or applies custom overrides
4. Uses `ITextChunkingService` to split the text into chunks
5. Creates `KnowledgeChunk` entities in the database with:
   - `SourceType = Manual`
   - Proper chunk indices
   - Token count estimates
   - Source information
6. Optionally calculates embeddings for all created chunks
7. Returns a comprehensive response with operation details

### New API Endpoint in `KnowledgeChunksController`

```csharp
[HttpPost]
[Route("AddTextAsKnowledgeChunks")]
public async Task<AddTextAsKnowledgeChunksResponse> AddTextAsKnowledgeChunks(
    [FromBody] AddTextAsKnowledgeChunksRequest request)
```

**Endpoint URL:** `POST /api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks`

## Usage Example

### Request
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "textContent": "This is a large amount of text that will be automatically chunked...",
  "source": "Product Documentation v1.0",
  "calculateEmbeddingsAfter": true,
  "customChunking": {
    "maxChars": 1000,
    "overlapChars": 100
  }
}
```

### Response
```json
{
  "success": true,
  "chunksCreated": 12,
  "message": "Successfully created 12 knowledge chunks from the provided text. Embeddings calculated for 12 chunks.",
  "errors": [],
  "embeddingResult": {
    "success": true,
    "totalProcessed": 12,
    "successCount": 12,
    "failureCount": 0,
    "message": "Embedding calculation completed. Processed: 12, Successful: 12, Failed: 0"
  },
  "duration": "00:00:35.2345678"
}
```

## Features

1. **Automatic Text Chunking**: Reuses the existing `ITextChunkingService` for consistent chunking behavior
2. **Configurable Parameters**: Override dataset defaults on a per-request basis
3. **Embedding Support**: Optionally calculate embeddings immediately after creation
4. **Error Handling**: Robust error handling with detailed error messages
5. **Progress Tracking**: Returns comprehensive statistics about the operation
6. **Tenant Awareness**: Properly isolates data by tenant
7. **Authorization**: Protected by `Pages_KnowledgeChunks_Create` permission

## Key Benefits

- **Large Text Support**: Can handle large amounts of text at once
- **Consistent with Web Crawler**: Uses the same chunking algorithm as web crawler
- **Clean Integration**: Leverages existing services and infrastructure
- **Flexible Configuration**: Supports per-request customization
- **Automatic Embeddings**: Can generate embeddings as part of the same operation
- **Full Audit Trail**: All chunks are properly tracked with source information

## Internal Methods

### `GetChunkingConfigForDataset()`
- Retrieves chunking configuration from the dataset's agent configuration
- Applies custom overrides if provided
- Defaults to standard chunking configuration if none specified

### `EstimateTokenCount()`
- Estimates token count using rough approximation (1 token ? 4 characters)
- Consistent with existing implementation

### `ExtractChunkIndex()`
- Parses chunk index from metadata string
- Format: "chunk_X|source:...|position:..."

## Modified Files

1. **`IKnowledgeChunksAppService.cs`**: Added interface method signature
2. **`KnowledgeChunksAppService.cs`**: 
   - Added `ITextChunkingService` dependency injection
   - Implemented `AddTextAsKnowledgeChunksAsync()` method
3. **`KnowledgeChunksController.cs`**: Added new HTTP endpoint

## Dependencies

- `ITextChunkingService`: For text chunking
- `IRepository<KnowledgeChunk>`: For database operations
- `IRepository<Dataset, Guid>`: For dataset lookup
- `IEmbeddingService`: For embedding calculation

## Permissions

- Required permission: `Pages_KnowledgeChunks_Create`
- Uses standard ABP authorization attributes

## Error Handling

The implementation includes comprehensive error handling:
- Validates required parameters
- Handles dataset not found scenarios
- Captures and logs chunk creation errors individually
- Continues processing even if some chunks fail
- Returns detailed error information in response
- Includes optional embedding calculation errors
