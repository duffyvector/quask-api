# Knowledge Chunk Embedding Staleness - Quick Reference

## What Was Added?

A **`TextContentHash` column** to track when chunk text changes, so you can detect if the embedding vector needs recalculation.

## Quick Setup

### 1. Run Migration

```bash
dotnet ef database update
```

This adds the `TextContentHash` column and indexes it.

---

## Key Methods

### Check if Embedding is Stale

```csharp
var chunk = await _knowledgeChunkRepository.GetAsync(id);

bool isStale = chunk.IsEmbeddingStale;  // Property on entity
// Returns true if:
//   - No embedding exists, OR
//   - Text was modified since embedding was calculated
```

### Get All Stale Embeddings in Dataset

```csharp
var staleChunks = await _embeddingValidationService
    .GetChunksWithStaleEmbeddingsAsync(datasetId);

foreach(var chunk in staleChunks)
{
    Logger.Info($"Chunk {chunk.Id} needs recalculation");
}
```

### Recalculate All Stale Embeddings

```csharp
var result = await _knowledgeChunksAppService
    .RecalculateStaleEmbeddingsAsync(datasetId);

Logger.Info($"Recalculated: {result.SuccessCount} embeddings");
```

### Get Embedding Statistics

```csharp
var stats = await _knowledgeChunksAppService
    .GetEmbeddingStatisticsAsync(datasetId);

Console.WriteLine($"Total: {stats.TotalChunks}");
Console.WriteLine($"With embeddings: {stats.ChunksWithEmbeddings}");
Console.WriteLine($"Stale: {stats.ChunksWithStaleEmbeddings}");
Console.WriteLine($"Missing: {stats.ChunksWithoutEmbeddings}");
Console.WriteLine($"Need work: {stats.ChunksThatNeedRecalculation}");
```

---

## How It Works

### Creating a Chunk

```csharp
var chunk = new KnowledgeChunk 
{ 
    ChunkText = "Hello world" 
};

// System automatically:
chunk.UpdateTextHash();  // Sets TextContentHash
```

### Editing a Chunk

```
User edits text: "Hello world" ? "Hello universe"

System detects:
  - TextContentHash still has hash of "Hello world"
  - Current text "Hello universe" has different hash
  - Therefore: chunk.IsEmbeddingStale = TRUE
```

### After Recalculation

```csharp
// System:
// 1. Generates new embedding from current text
// 2. Updates EmbeddingVector
// 3. Calls chunk.UpdateTextHash()
// 4. TextContentHash now matches current text
// 5. chunk.IsEmbeddingStale = FALSE
```

---

## Database Column

```sql
-- Added column
ALTER TABLE KnowledgeChunks 
ADD TextContentHash INT NOT NULL DEFAULT 0;

-- Added index for fast queries
CREATE INDEX IX_KnowledgeChunks_TextContentHash 
ON KnowledgeChunks(TextContentHash);
```

---

## Properties

### On KnowledgeChunk Entity

| Property | Type | Purpose |
|----------|------|---------|
| `TextContentHash` | `int` | Hash of current chunk text |
| `IsEmbeddingStale` | `bool` | Read-only property, `true` if embedding out of date |

### Helper Methods

```csharp
// Static method to compute hash
int hash = KnowledgeChunk.GetTextHash("some text");

// Instance method to update hash
chunk.UpdateTextHash();  // Sets TextContentHash from current ChunkText
```

---

## Scenarios

### Scenario 1: User Modifies Chunk Text

```
Before:
  ChunkText = "Original content"
  EmbeddingVector = [0.1, 0.2, 0.3, ...]
  TextContentHash = 12345
  IsEmbeddingStale = FALSE ?

User edits to:
  ChunkText = "Modified content"
  
After update:
  ChunkText = "Modified content"
  EmbeddingVector = [0.1, 0.2, 0.3, ...] (UNCHANGED)
  TextContentHash = 12345 (UNCHANGED - marks as stale!)
  IsEmbeddingStale = TRUE ? ? Detected!

User clicks "Recalculate":
  EmbeddingVector = [0.4, 0.5, 0.6, ...] (NEW)
  TextContentHash = 54321 (UPDATED to current text)
  IsEmbeddingStale = FALSE ?
```

### Scenario 2: Batch Import

```
Import 1000 chunks:
  TextContentHash initialized for each
  EmbeddingVector = null
  IsEmbeddingStale = TRUE for all

User clicks "Calculate Embeddings":
  System generates embeddings for all
  TextContentHash updated for all
  IsEmbeddingStale = FALSE for all
```

### Scenario 3: Web Crawl

```
First crawl:
  Chunks created with TextContentHash
  No embeddings yet
  Status: Needs embeddings

Second crawl (same URL):
  Chunks updated if text changed
  If text changed: marked as stale
  If text same: no change

User recalculates stale only:
  Only modified chunks get new embeddings
  Saves API calls!
```

---

## Integration Points

### Services Modified

- **EmbeddingService** - Marks embeddings as current after calculation
- **KnowledgeChunksAppService** - Detects text changes on edit
- **WebCrawlAppService** - Initializes hash for new chunks
- **EmbeddingValidationService** - NEW service for staleness checks

### New Methods

```csharp
// EmbeddingService
public async Task<int> RecalculateStaleEmbeddingsAsync(Guid datasetId)

// KnowledgeChunksAppService
public async Task<EmbeddingStatisticsDto> GetEmbeddingStatisticsAsync(Guid datasetId)
public async Task<CalculateEmbeddingsResponse> RecalculateStaleEmbeddingsAsync(Guid datasetId)

// EmbeddingValidationService (entire service is new)
public bool IsEmbeddingStale(KnowledgeChunk chunk)
public Task<List<KnowledgeChunk>> GetChunksWithStaleEmbeddingsAsync(Guid datasetId)
public Task<List<KnowledgeChunk>> GetChunksWithMissingEmbeddingsAsync(Guid datasetId)
public void MarkEmbeddingAsStale(KnowledgeChunk chunk)
public void MarkEmbeddingAsCurrent(KnowledgeChunk chunk)
public Task<EmbeddingStatisticsDto> GetEmbeddingStatisticsAsync(Guid datasetId)
```

---

## API Usage Examples

### REST Example: Get Statistics

```
GET /api/services/app/knowledgeChunks/embedding-statistics?datasetId=550e8400-e29b-41d4-a716-446655440000

Response:
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "totalChunks": 1000,
  "chunksWithEmbeddings": 950,
  "chunksWithStaleEmbeddings": 50,
  "chunksWithoutEmbeddings": 0,
  "chunksThatNeedRecalculation": 50,
  "embeddingCompletionPercentage": 95.0
}
```

### REST Example: Recalculate Stale

```
POST /api/services/app/knowledgeChunks/recalculate-stale-embeddings

Body:
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000"
}

Response:
{
  "success": true,
  "successCount": 50,
  "failureCount": 0,
  "totalProcessed": 50,
  "message": "Successfully recalculated 50 stale embeddings..."
}
```

---

## Common Issues

| Issue | Solution |
|-------|----------|
| "IsEmbeddingStale not found" | Rebuild project, ensure migration ran |
| "TextContentHash is 0" | Call `chunk.UpdateTextHash()` after creating |
| "Stale chunks not detected" | Make sure text was actually modified |
| "Recalculation too slow" | Use batch endpoint, add delays between API calls |

---

## Testing Quick Check

```csharp
// Test 1: Hash works
var chunk = new KnowledgeChunk { ChunkText = "Test" };
chunk.UpdateTextHash();
Assert.IsTrue(chunk.TextContentHash > 0);

// Test 2: Staleness detected
chunk.ChunkText = "Changed";
chunk.EmbeddingVector = new float[1536];
Assert.IsTrue(chunk.IsEmbeddingStale);

// Test 3: Recalculation works
chunk.UpdateTextHash();
Assert.IsFalse(chunk.IsEmbeddingStale);
```

---

## Performance Impact

| Operation | Cost | Notes |
|-----------|------|-------|
| Create chunk | +1 int hash | Negligible |
| Check if stale | Instant | Local comparison |
| Query stale chunks | Fast | Indexed column |
| Recalculate | Slow | API calls to embedding service |

---

## Summary

? **Added:** `TextContentHash` column to `KnowledgeChunks`  
? **Automatic:** Text change detection  
? **Easy to use:** `chunk.IsEmbeddingStale` property  
? **API ready:** Methods for batch recalculation  
? **Backward compatible:** Existing chunks auto-migrated  

