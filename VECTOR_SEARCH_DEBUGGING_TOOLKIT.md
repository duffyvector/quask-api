# Vector Search Debugging Toolkit

## Quick Diagnostic Queries

### 1. Check Embedding Coverage by Dataset

```sql
-- See how many chunks have embeddings in each dataset
SELECT 
    d.Id,
    d.Name,
    COUNT(kc.Id) as TotalChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL THEN 1 END) as ChunksWithEmbeddings,
    COUNT(CASE WHEN kc.EmbeddingVector IS NULL THEN 1 END) as MissingEmbeddings,
    COUNT(CASE WHEN kc.Inactive = 1 THEN 1 END) as InactiveChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL AND kc.Inactive = 0 THEN 1 END) as SearchableChunks,
    ROUND(100.0 * COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL THEN 1 END) / NULLIF(COUNT(kc.Id), 0), 2) as EmbeddingCoveragePercent
FROM Datasets d
LEFT JOIN KnowledgeChunks kc ON d.Id = kc.DatasetId
GROUP BY d.Id, d.Name
ORDER BY d.Name;
```

### 2. Find Chunks Without Embeddings

```sql
-- Find chunks that need embeddings calculated
SELECT 
    kc.Id,
    kc.ChunkIndex,
    kc.Source,
    LEFT(kc.ChunkText, 100) as ChunkPreview,
    kc.SourceType,
    d.Name as DatasetName
FROM KnowledgeChunks kc
LEFT JOIN Datasets d ON kc.DatasetId = d.Id
WHERE kc.EmbeddingVector IS NULL
  AND kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
ORDER BY kc.Source, kc.ChunkIndex;
```

### 3. Find Empty or Corrupted Embeddings

```sql
-- Find chunks with invalid embeddings
SELECT 
    kc.Id,
    kc.ChunkIndex,
    kc.Source,
    LEFT(kc.ChunkText, 100) as ChunkPreview,
    CASE 
        WHEN kc.EmbeddingVector IS NULL THEN 'NULL'
        WHEN DATALENGTH(kc.EmbeddingVector) = 0 THEN 'EMPTY (0 bytes)'
        WHEN DATALENGTH(kc.EmbeddingVector) < 6000 THEN 'TOO SMALL'
        WHEN DATALENGTH(kc.EmbeddingVector) > 10000 THEN 'TOO LARGE'
        ELSE 'VALID'
    END as EmbeddingStatus,
    DATALENGTH(kc.EmbeddingVector) as VectorSizeBytes
FROM KnowledgeChunks kc
WHERE kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
  AND (kc.EmbeddingVector IS NULL OR DATALENGTH(kc.EmbeddingVector) < 100)
ORDER BY kc.Source, kc.ChunkIndex;
```

### 4. List All Inactive Chunks

```sql
-- Inactive chunks won't be found by search
SELECT 
    kc.Id,
    kc.ChunkIndex,
    kc.Source,
    LEFT(kc.ChunkText, 80) as ChunkPreview,
    kc.Inactive,
    kc.LastIndexedAt,
    d.Name as DatasetName
FROM KnowledgeChunks kc
LEFT JOIN Datasets d ON kc.DatasetId = d.Id
WHERE kc.Inactive = 1
  AND kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
ORDER BY kc.Source, kc.ChunkIndex;
```

### 5. Chunks by Source Type

```sql
-- Understand distribution of chunk types
SELECT 
    kc.SourceType,
    COUNT(*) as TotalChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbeddings,
    COUNT(CASE WHEN kc.Inactive = 0 THEN 1 END) as ActiveChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL AND kc.Inactive = 0 THEN 1 END) as SearchableChunks
FROM KnowledgeChunks kc
WHERE kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
GROUP BY kc.SourceType
ORDER BY kc.SourceType;
```

### 6. Chunks from Specific Source URL

```sql
-- See all chunks from a crawled page
SELECT 
    kc.ChunkIndex,
    kc.Source,
    LEFT(kc.ChunkText, 100) as TextPreview,
    kc.TokenCount,
    CASE WHEN kc.EmbeddingVector IS NULL THEN 'NO' ELSE 'YES' END as HasEmbedding,
    kc.Inactive
FROM KnowledgeChunks kc
WHERE kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
  AND kc.Source = 'https://example.com/page-url-here'
ORDER BY kc.ChunkIndex;
```

### 7. Large Chunks That Might Reduce Search Quality

```sql
-- Chunks that are very large (>3000 chars) might have lower relevance
SELECT 
    kc.Id,
    kc.ChunkIndex,
    kc.Source,
    LEN(kc.ChunkText) as CharCount,
    kc.TokenCount,
    LEFT(kc.ChunkText, 80) as Preview
FROM KnowledgeChunks kc
WHERE kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
  AND LEN(kc.ChunkText) > 3000
ORDER BY LEN(kc.ChunkText) DESC;
```

### 8. Recently Indexed Chunks

```sql
-- See recent search activity
SELECT TOP 20
    kc.Id,
    kc.ChunkIndex,
    kc.Source,
    LEFT(kc.ChunkText, 80) as Preview,
    kc.LastIndexedAt,
    DATEDIFF(HOUR, kc.LastIndexedAt, GETUTCDATE()) as HoursSinceIndexed
FROM KnowledgeChunks kc
WHERE kc.DatasetId = 'YOUR_DATASET_GUID_HERE'
ORDER BY kc.LastIndexedAt DESC;
```

---

## Manual Similarity Calculation

To test if a chunk would be found:

```csharp
// SQL: Get the chunk and its embedding
var chunk = await db.KnowledgeChunks.FirstOrDefaultAsync(k => k.Id == chunkId);

// Generate query embedding
var queryEmbedding = await embeddingService.GenerateEmbeddingAsync("warranty");

// Calculate similarity
var chunkEmbedding = chunk.EmbeddingVector;
float similarity = CosineSimilarity(queryEmbedding, chunkEmbedding);

Logger.Info($"Similarity: {similarity}"); // 0.0 to 1.0

if (similarity >= 0.60f)
    Logger.Info("? Would be found");
else
    Logger.Info($"? NOT found (below 0.60 threshold)");
```

---

## Database Index Check

```sql
-- Verify indexes exist for search performance
SELECT 
    i.name as IndexName,
    i.type_desc as IndexType,
    c.name as ColumnName
FROM sys.indexes i
JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
WHERE OBJECT_NAME(i.object_id) = 'KnowledgeChunks'
ORDER BY i.name, ic.key_ordinal;
```

---

## Fix: Add Missing Index

If search is slow, create this index:

```sql
-- Optimize vector search
CREATE INDEX IX_KnowledgeChunks_Dataset_Active_Search
ON KnowledgeChunks(DatasetId, Inactive)
INCLUDE (EmbeddingVector, ChunkText)
WHERE EmbeddingVector IS NOT NULL AND Inactive = 0;
```

---

## Diagnostic Report Generator

Run this comprehensive check:

```sql
-- Complete health check
SELECT 
    'DATASET SUMMARY' as Category,
    COUNT(*) as Value,
    0 as SecondaryValue
FROM Datasets

UNION ALL

SELECT 
    'TOTAL CHUNKS',
    COUNT(*),
    0
FROM KnowledgeChunks

UNION ALL

SELECT 
    'CHUNKS WITH EMBEDDINGS',
    COUNT(*),
    ROUND(100.0 * COUNT(*) / NULLIF((SELECT COUNT(*) FROM KnowledgeChunks), 0), 2)
FROM KnowledgeChunks
WHERE EmbeddingVector IS NOT NULL

UNION ALL

SELECT 
    'INACTIVE CHUNKS',
    COUNT(*),
    0
FROM KnowledgeChunks
WHERE Inactive = 1

UNION ALL

SELECT 
    'SEARCHABLE CHUNKS',
    COUNT(*),
    0
FROM KnowledgeChunks
WHERE EmbeddingVector IS NOT NULL AND Inactive = 0;
```

---

## Common Issues & Fixes

### Issue: "Search returns nothing"

**Check 1: Do chunks exist?**
```sql
SELECT COUNT(*) FROM KnowledgeChunks WHERE DatasetId = 'guid'
-- If 0: Crawl website first
```

**Check 2: Do they have embeddings?**
```sql
SELECT COUNT(*) FROM KnowledgeChunks 
WHERE DatasetId = 'guid' AND EmbeddingVector IS NULL
-- If > 0: Calculate embeddings
```

**Check 3: Are they active?**
```sql
SELECT COUNT(*) FROM KnowledgeChunks 
WHERE DatasetId = 'guid' AND Inactive = 1
-- If > 0: Activate them
```

### Issue: "Some relevant chunks missing"

**Check: Is threshold too high?**
```csharp
// Change from 0.60 to 0.50
similarityThreshold = 0.50f
```

**Check: Is TopK too small?**
```csharp
// Change from 5 to 10
topK = 10
```

### Issue: "Search is slow"

**Check: Indexes exist?**
```sql
-- Run index check query above
-- Create missing indexes
```

**Check: Too many unindexed columns?**
```sql
-- Reduce columns in SELECT
-- Use specific columns only
```

---

## Template: Your Dataset Analysis

Replace `YOUR_DATASET_GUID_HERE` and run:

```sql
DECLARE @DatasetId UNIQUEIDENTIFIER = 'YOUR_DATASET_GUID_HERE';

-- Summary stats
SELECT 
    d.Name as DatasetName,
    COUNT(kc.Id) as TotalChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL THEN 1 END) as ChunksWithEmbeddings,
    COUNT(CASE WHEN kc.Inactive = 0 THEN 1 END) as ActiveChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL AND kc.Inactive = 0 THEN 1 END) as Searchable
FROM Datasets d
LEFT JOIN KnowledgeChunks kc ON d.Id = kc.DatasetId
WHERE d.Id = @DatasetId
GROUP BY d.Name;

-- Sample chunks
SELECT TOP 5
    kc.ChunkIndex,
    kc.Source,
    LEFT(kc.ChunkText, 80) as Preview,
    CASE WHEN kc.EmbeddingVector IS NULL THEN 'NO' ELSE 'YES' END as Embedding,
    CASE WHEN kc.Inactive = 1 THEN 'INACTIVE' ELSE 'ACTIVE' END as Status
FROM KnowledgeChunks kc
WHERE kc.DatasetId = @DatasetId
ORDER BY kc.Id;
```

---

## Next Steps

1. **Run diagnostic query 1** - Check embedding coverage
2. **Run diagnostic query 2** - Find missing embeddings
3. **If needed:** Calculate missing embeddings via UI or API
4. **Test search** - Try your query again
5. **If still failing:** Share diagnostic output for deeper debugging

---

## Performance Baseline

For reference, healthy dataset stats:

| Metric | Healthy | Warning | Critical |
|--------|---------|---------|----------|
| Embedding Coverage | >95% | 50-95% | <50% |
| Searchable Chunks | >100 | 10-100 | <10 |
| Avg Chunk Size | 800-1200 chars | 1-799 or 1201+ | - |
| Max Chunk Size | <5000 | 5000-10000 | >10000 |
| Inactive Chunks | <5% | 5-20% | >20% |

---

## Questions to Ask

When search isn't working:
1. ? Do embeddings exist? 
2. ? Are chunks active?
3. ? Is threshold reasonable?
4. ? Are TopK results enough?
5. ? Is chunk text quality good?

Not:
? What's the ChunkIndex?
