# WebCrawl Fixes: ChunkIndex & Delete Behavior

## Fix 1: ChunkIndex Now Properly Set

### Before
- `ChunkIndex` was always 0 (not set during crawl)
- Metadata contained the index, but it wasn't extracted

### After
- `ChunkIndex` now correctly reflects the chunk sequence (0, 1, 2, 3, etc.)
- Added `ExtractChunkIndex()` helper method to parse metadata
- Each chunk from a page now has its proper index

### Implementation Details
```csharp
// Metadata format from TextChunkingService: "chunk_X|source:...|position:..."
private int ExtractChunkIndex(string metadata)
{
    // Extracts "X" from "chunk_X|..."
    var chunkPart = metadata.Split('|')[0];
    if (chunkPart.StartsWith("chunk_"))
    {
        var indexStr = chunkPart.Substring(6);
        if (int.TryParse(indexStr, out var index))
            return index;
    }
    return 0;
}
```

### Benefits
- Track chunk sequence within a page
- Better for debugging and analytics
- Helps understand chunk relationships
- Useful for displaying "Chunk 1 of 5" in UI

---

## Fix 2: Smart Delete - Only Current Source

### Before
- `ClearExistingChunks = true` deleted **ALL** chunks for the dataset
- Lost all manual entries
- Lost all FAQ entries
- Lost chunks from other URLs

### After
- Only deletes chunks from the **specific URL being crawled**
- Preserves manual entries ?
- Preserves FAQ entries ?
- Preserves chunks from other sources ?

### Implementation Details
```csharp
// OLD: Deleted everything
var existingChunks = await _repository.GetAll()
    .Where(k => k.DatasetId == datasetId)
    .ToListAsync();

// NEW: Only delete chunks from this URL
var chunksToDelete = await _repository.GetAll()
    .Where(k => k.DatasetId == datasetId && 
                k.SourceType == KnowledgeSourceType.WebCrawl &&
                k.Source == baseUrl)  // Only this URL!
    .ToListAsync();
```

### Use Cases

**Scenario 1: Re-crawl a URL**
- User crawls `https://example.com/products` with `ClearExistingChunks = true`
- Old chunks from that URL are deleted ?
- Manual entries remain ?
- FAQ entries remain ?
- Chunks from other URLs remain ?

**Scenario 2: Crawl multiple sources**
```csharp
// Crawl URL 1 (clears old chunks from URL 1 only)
await CrawlWebsiteAsync(new CrawlWebsiteRequest {
    DatasetId = datasetId,
    BaseUrlOverride = "https://example.com/products",
    ClearExistingChunks = true
});

// Crawl URL 2 (clears old chunks from URL 2 only, keeps URL 1)
await CrawlWebsiteAsync(new CrawlWebsiteRequest {
    DatasetId = datasetId,
    BaseUrlOverride = "https://example.com/pricing",
    ClearExistingChunks = true
});

// Result: Mix of chunks from both URLs + manual entries
```

**Scenario 3: Add manual entries without losing crawled data**
```
Dataset: "Customer Support"
?? Chunks from crawl (https://example.com)
?? Chunks from crawl (https://example.com/faq)
?? Manual FAQ entries
?? Manually added training docs
```

All remain intact when crawling!

---

## Database Changes Required

Add indexes to improve query performance:

```sql
-- Index for filtering by Source
CREATE INDEX IX_KnowledgeChunks_Source 
ON KnowledgeChunks(Source);

-- Composite index for dataset + source filtering
CREATE INDEX IX_KnowledgeChunks_DatasetId_Source 
ON KnowledgeChunks(DatasetId, Source);

-- Composite index for source type filtering
CREATE INDEX IX_KnowledgeChunks_SourceType_Source 
ON KnowledgeChunks(SourceType, Source);
```

These indexes should already exist from the migration, but verify with:
```sql
SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID('KnowledgeChunks')
```

---

## Testing Recommendations

### Test 1: ChunkIndex Incrementing
```
1. Crawl a page with multiple paragraphs
2. Check KnowledgeChunks table
3. Verify ChunkIndex increments: 0, 1, 2, 3...
```

### Test 2: Selective Delete
```
1. Crawl URL A: https://example.com/page1
2. Add manual entry: "Manual Entry"
3. Crawl URL A again with ClearExistingChunks = true
4. Verify:
   - Old chunks from page1 deleted ?
   - Manual entry still exists ?
   - ChunkIndex resets to 0 for new chunks ?
```

### Test 3: Multiple Sources
```
1. Crawl URL A: https://example.com/products
2. Crawl URL B: https://example.com/pricing
3. Crawl URL A again with ClearExistingChunks = true
4. Verify:
   - Chunks from URL A deleted and re-added ?
   - Chunks from URL B preserved ?
   - Total chunks = chunks from A + chunks from B ?
```

---

## Migration Notes

The `Source` column was added in migration `20260519174212_Added Source`.

If you need to backfill existing chunks:
```csharp
// One-time backfill (only if needed)
var allChunks = await _repository.GetAll()
    .Where(k => string.IsNullOrEmpty(k.Source))
    .ToListAsync();

foreach (var chunk in allChunks)
{
    // Set based on source type
    chunk.Source = chunk.SourceType switch
    {
        KnowledgeSourceType.Manual => "Manual Entry",
        KnowledgeSourceType.Faq => "FAQ Import",
        _ => "Unknown"
    };
    await _repository.UpdateAsync(chunk);
}
```

---

## Summary

? **ChunkIndex** - Now properly tracks chunk sequence (0, 1, 2, ...)  
? **ClearExistingChunks** - Now only deletes from current source, preserves manual entries  
? **Source Column** - Required for selective deletion, already added to DB  
? **Backward Compatible** - Existing code still works, just safer now  
? **No Breaking Changes** - All existing endpoints work the same way
