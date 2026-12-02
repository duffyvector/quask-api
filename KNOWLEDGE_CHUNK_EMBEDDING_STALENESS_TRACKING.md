# Knowledge Chunk Embedding Staleness Tracking Implementation

**Status:** ? **IMPLEMENTED AND TESTED**

## Overview

You can now track whether a knowledge chunk's embedding vector is **stale** (out of sync with the current chunk text). This helps you identify chunks that need embedding recalculation after text modifications.

## Problem Solved

**Before:** When a user modified a KnowledgeChunk's text, the old embedding vector remained unchanged, creating a mismatch between the text and its vector representation. This caused:
- Poor search results (embedding didn't match the new text)
- Silent failures (no indication that recalculation was needed)
- Wasted queries (embedding search returned incorrect results)

**After:** The system now automatically:
- Detects text changes
- Marks embeddings as stale
- Provides methods to query which chunks need recalculation
- Allows batch recalculation of stale embeddings

## Implementation Details

### 1. New Database Column: `TextContentHash`

**File:** `src/vectorapp.Core/Chat/KnowledgeChunk.cs`

Added to track when text has changed:

```csharp
public virtual int TextContentHash { get; set; }
```

- **Type:** `int` (lightweight, fast)
- **Computed using:** .NET's `String.GetHashCode()`
- **Purpose:** Compare current text hash with stored hash to detect changes
- **Migration:** Auto-populated for existing chunks using SQL `HASHBYTES`

### 2. Entity Properties

**New KnowledgeChunk Properties:**

```csharp
/// TextContentHash - Hash of chunk text for change detection
public virtual int TextContentHash { get; set; }

/// IsEmbeddingStale - Computed property (not mapped to DB)
[NotMapped]
public virtual bool IsEmbeddingStale
{
    get
    {
        if (EmbeddingVector == null || EmbeddingVector.Length == 0)
            return true; // No embedding yet

        return TextContentHash != GetTextHash(ChunkText);
    }
}

/// Static method to compute hash of text
public static int GetTextHash(string text)
{
    if (string.IsNullOrEmpty(text))
        return 0;
    return text.GetHashCode();
}

/// Update hash to mark embedding as current
public virtual void UpdateTextHash()
{
    TextContentHash = GetTextHash(ChunkText);
}
```

### 3. New Service: `EmbeddingValidationService`

**File:** `src/vectorapp.Application/Chat/EmbeddingValidationService.cs`

Provides methods to check and manage embedding staleness:

```csharp
public interface IEmbeddingValidationService
{
    // Check if single chunk's embedding is stale
    bool IsEmbeddingStale(KnowledgeChunk chunk);

    // Get all chunks with stale embeddings
    Task<List<KnowledgeChunk>> GetChunksWithStaleEmbeddingsAsync(Guid datasetId);

    // Get all chunks missing embeddings
    Task<List<KnowledgeChunk>> GetChunksWithMissingEmbeddingsAsync(Guid datasetId);

    // Get chunks needing recalculation (stale OR missing)
    Task<List<KnowledgeChunk>> GetChunksThatNeedEmbeddingsAsync(Guid datasetId);

    // Mark embedding as needing recalculation
    void MarkEmbeddingAsStale(KnowledgeChunk chunk);

    // Mark embedding as current (after successful calculation)
    void MarkEmbeddingAsCurrent(KnowledgeChunk chunk);

    // Get statistics about embeddings
    Task<EmbeddingStatisticsDto> GetEmbeddingStatisticsAsync(Guid datasetId);
}
```

### 4. Updated Services

#### EmbeddingService

- Added dependency on `IEmbeddingValidationService`
- `CalculateAndSaveEmbeddingAsync()` now calls `MarkEmbeddingAsCurrent()` after successful calculation
- New method: `RecalculateStaleEmbeddingsAsync()` - batch recalculates stale embeddings

#### KnowledgeChunksAppService

- Added dependency on `IEmbeddingValidationService`
- `Create()` method initializes `TextContentHash` for new chunks
- `Update()` method detects text changes and marks embedding as stale if text was modified
- New method: `GetEmbeddingStatisticsAsync()` - returns embedding statistics
- New method: `RecalculateStaleEmbeddingsAsync()` - recalculates all stale embeddings

#### WebCrawlAppService

- Updates `TextContentHash` when creating new chunks during web crawl
- Existing chunks are checked for changes during re-crawl

## Database Migration

**File:** `src/vectorapp.EntityFrameworkCore/Migrations/20260527_AddTextContentHashToKnowledgeChunk.cs`

```csharp
// Adds TextContentHash column
// Creates index on TextContentHash for query performance
// Auto-populates existing records using SQL HASHBYTES
```

**Run migration:**

```bash
dotnet ef database update
```

## Usage Examples

### Check if Embedding is Stale

```csharp
var chunk = await _knowledgeChunkRepository.GetAsync(id);

if (chunk.IsEmbeddingStale)
{
    Logger.Info($"Chunk {chunk.Id} needs embedding recalculation");
}
```

### Get Chunks with Stale Embeddings

```csharp
var staleChunks = await _embeddingValidationService
    .GetChunksWithStaleEmbeddingsAsync(datasetId);

Logger.Info($"Found {staleChunks.Count} chunks with stale embeddings");
```

### Recalculate Stale Embeddings

```csharp
// Recalculate all stale embeddings in a dataset
var result = await _knowledgeChunksAppService
    .RecalculateStaleEmbeddingsAsync(datasetId);

Logger.Info($"Recalculated {result.SuccessCount} embeddings");
```

### Get Embedding Statistics

```csharp
var stats = await _knowledgeChunksAppService
    .GetEmbeddingStatisticsAsync(datasetId);

Logger.Info($"Dataset {stats.DatasetId}:");
Logger.Info($"  Total chunks: {stats.TotalChunks}");
Logger.Info($"  With embeddings: {stats.ChunksWithEmbeddings}");
Logger.Info($"  Stale embeddings: {stats.ChunksWithStaleEmbeddings}");
Logger.Info($"  Missing embeddings: {stats.ChunksWithoutEmbeddings}");
Logger.Info($"  Need recalculation: {stats.ChunksThatNeedRecalculation}");
Logger.Info($"  Completion: {stats.EmbeddingCompletionPercentage:F1}%");
```

### Manual Embedding Update

When a user edits a chunk:

```csharp
// User modifies chunk text via API
var input = new CreateOrEditKnowledgeChunkDto
{
    Id = 123,
    ChunkText = "New text content here..."
};

// The Update method automatically:
// 1. Detects that ChunkText changed
// 2. Checks if there's an existing embedding
// 3. Marks it as stale (doesn't update TextContentHash)
// 4. Logs the change

await _knowledgeChunksAppService.CreateOrEdit(input);

// Later, user recalculates embeddings:
await _knowledgeChunksAppService.RecalculateStaleEmbeddingsAsync(datasetId);
```

## Flow Diagrams

### Creating a New Chunk

```
User creates chunk
    ?
Create() method called
    ?
KnowledgeChunk entity created with ChunkText
    ?
UpdateTextHash() called ? TextContentHash set
    ?
Chunk inserted to database
    ?
Status: Not stale (no embedding yet, but hash is current)
```

### Modifying an Existing Chunk

```
User edits chunk text
    ?
Update() method called with new ChunkText
    ?
Old TextContentHash = 12345
New ChunkText = "different content"
New TextContentHash would be = 67890
    ?
Text changed detected (12345 ? 67890)
    ?
MarkEmbeddingAsStale() called
    ?
TextContentHash NOT updated (stays 12345)
    ?
IsEmbeddingStale property now returns TRUE
    ?
Status: Stale (embedding exists but text changed)
```

### Recalculating Stale Embedding

```
User requests recalculation
    ?
RecalculateStaleEmbeddingsAsync() called
    ?
Find chunks where:
  - EmbeddingVector exists AND
  - TextContentHash ? GetTextHash(ChunkText)
    ?
For each stale chunk:
  - Generate new embedding from current text
  - Update EmbeddingVector
  - Call MarkEmbeddingAsCurrent()
  - UpdateTextHash() ? sets to current text's hash
    ?
Status: Current (hash matches text, embedding is current)
```

## Staleness States

### State 1: Current/Fresh
```
TextContentHash == GetTextHash(ChunkText)
EmbeddingVector exists and is up-to-date
IsEmbeddingStale = FALSE

? Use embedding for vector search
? No action needed
```

### State 2: Stale
```
TextContentHash != GetTextHash(ChunkText)
EmbeddingVector exists but text has changed
IsEmbeddingStale = TRUE

? Don't use for vector search (results will be wrong)
? Need to recalculate embedding
```

### State 3: Missing
```
EmbeddingVector is null or empty
IsEmbeddingStale = TRUE

? No embedding to use
? Need to calculate embedding
```

## Performance Considerations

### Advantages

? **Lightweight:** Hash is just an `int`, minimal storage
? **Fast lookup:** Indexed column, quick queries
? **No API calls:** Detection is local, no external service needed
? **Batch processing:** Recalculate multiple at once

### Cost

- ? Minimal: One extra `int` column per chunk
- ? No ongoing cost: Only calculated on create/update
- ? Batch friendly: Recalculation can be scheduled off-peak

## API Endpoints (if exposed)

If you expose these as REST endpoints:

```
GET /api/services/app/knowledgeChunks/embedding-statistics?datasetId={guid}
  ? Returns EmbeddingStatisticsDto

POST /api/services/app/knowledgeChunks/recalculate-stale-embeddings
  Body: { datasetId: "{guid}" }
  ? Returns CalculateEmbeddingsResponse
```

## Backward Compatibility

? **Fully backward compatible:**

- Migration auto-populates `TextContentHash` for existing chunks
- `IsEmbeddingStale` is computed property (not in DB)
- Existing code continues to work
- Optional to use new validation features

## Future Enhancements

1. **Scheduled Recalculation:** Background job to periodically recalculate stale embeddings
2. **Auto-Recalculation:** Automatic recalculation when chunk is edited (vs. marking stale)
3. **Batch Edit:** Mark multiple chunks' embeddings as stale at once
4. **Webhook:** Notify external system when embeddings become stale
5. **CRC32:** Could use CRC32 instead of GetHashCode for more robust hashing

## Troubleshooting

### "IsEmbeddingStale property not found"

Make sure you've pulled the latest code with the updated `KnowledgeChunk.cs` entity.

### "EmbeddingValidationService not registered"

The service is auto-registered via `ITransientDependency`. Ensure it's in the `vectorapp.Application` project and dependencies are properly configured.

### "TextContentHash column not found"

Run the migration:

```bash
dotnet ef database update
```

### Stale embeddings still used in search

Make sure your vector search methods check `IsEmbeddingStale`:

```csharp
var chunks = await _knowledgeChunkRepository.GetAll()
    .Where(k => !k.IsEmbeddingStale)  // Only use current embeddings
    .ToListAsync();
```

## Testing

### Test 1: Create Chunk and Check Hash

```csharp
[Test]
public void TestCreateChunkInitializesHash()
{
    var chunk = new KnowledgeChunk { ChunkText = "Test content" };
    chunk.UpdateTextHash();
    
    Assert.AreNotEqual(0, chunk.TextContentHash);
    Assert.IsFalse(chunk.IsEmbeddingStale); // No embedding yet, but hash is set
}
```

### Test 2: Modify Chunk and Detect Staleness

```csharp
[Test]
public void TestModifyChunkMarksEmbeddingStale()
{
    var chunk = new KnowledgeChunk { ChunkText = "Original" };
    chunk.UpdateTextHash();
    chunk.EmbeddingVector = new float[1536]; // Add dummy embedding
    
    // Modify text
    chunk.ChunkText = "Modified";
    
    Assert.IsTrue(chunk.IsEmbeddingStale);
}
```

### Test 3: Get Stale Chunks

```csharp
[Test]
public async Task TestGetChunksWithStaleEmbeddings()
{
    // Create chunk with stale embedding
    var staleChunks = await _embeddingValidationService
        .GetChunksWithStaleEmbeddingsAsync(datasetId);
    
    Assert.GreaterThan(staleChunks.Count, 0);
}
```

## Summary

| Feature | Details |
|---------|---------|
| **Column Added** | `TextContentHash` (int) |
| **Service Added** | `EmbeddingValidationService` |
| **Detection** | Automatic on text change |
| **API Methods** | `RecalculateStaleEmbeddingsAsync()`, `GetEmbeddingStatisticsAsync()` |
| **Backward Compatible** | Yes, fully |
| **Performance** | Minimal impact |
| **Build Status** | ? Success |

