# Quick Answer: ChunkIndex & Vector Search

## What is ChunkIndex?

**ChunkIndex** = Sequential number of chunk from a page

```
Page: https://example.com/products
?? ChunkIndex 0: "Product name..."
?? ChunkIndex 1: "Product specs..."
?? ChunkIndex 2: "Product warranty..."
?? ChunkIndex 3: "Contact info..."
```

## Does ChunkIndex Affect Search?

**NO ?**

Vector search **ignores ChunkIndex completely**. It only uses:
- **Embedding vectors** (semantic meaning)
- **Similarity threshold** (0.60 = 60% match)
- **TopK** (return max 5 results)

## Why Your Search Misses Things

### Most Common Reason: No Embeddings

```sql
-- Check if chunks have embeddings
SELECT COUNT(*) 
FROM KnowledgeChunks 
WHERE EmbeddingVector IS NULL;
```

**Fix:** Calculate embeddings
- UI: Knowledge Chunks ? Select all ? Calculate Embeddings
- API: POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset

### Second Most Common: Threshold Too High

Current: `similarityThreshold = 0.60` (60% match required)

Some relevant chunks might score 0.55-0.59 and get excluded.

**Fix:** Lower to 0.50

### Third: Only Getting 5 Results

Current: `topK = 5` (max 5 results)

Need more? Change to 10 or 15.

---

## How Vector Search Works (Simple Version)

```
1. User enters query: "warranty"
2. System converts to embedding (numbers)
3. Compare query embedding to each chunk's embedding
4. Score each comparison (0.0 to 1.0)
5. Keep scores >= 0.60
6. Return top 5 highest scores

ChunkIndex: Not involved ?
```

---

## Debug Checklist

- [ ] Chunks have embeddings? `SELECT COUNT(CASE WHEN EmbeddingVector IS NULL...`
- [ ] Chunks are active? `WHERE Inactive = 0`
- [ ] Threshold not too high? Try 0.50 instead of 0.60
- [ ] TopK not too small? Try 10 instead of 5

---

## SQL to Diagnose

```sql
-- Run this for your dataset
SELECT 
    COUNT(*) as Total,
    COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbedding,
    COUNT(CASE WHEN Inactive = 1 THEN 1 END) as Inactive,
    COUNT(CASE WHEN EmbeddingVector IS NOT NULL AND Inactive = 0 THEN 1 END) as Searchable
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_GUID'
```

**If Searchable < 10:** Likely search issue

---

## What ChunkIndex IS Used For

? Tracking chunk sequence  
? Debugging and reference  
? UI display ("Chunk 3 of 5")  
? Optional filtering  

---

## What ChunkIndex IS NOT Used For

? Vector search relevance  
? Ranking results  
? Filtering search results  
? Similarity calculation  

---

## Bottom Line

**Your search isn't missing results because of ChunkIndex.**

**Likely culprits:**
1. No embeddings calculated
2. Threshold too high (0.60)
3. Not enough results requested (TopK=5)
4. Chunks marked inactive
5. Chunk text doesn't match query semantically

---

## Next Steps

1. **Run diagnostic SQL** ? See embedding coverage
2. **Calculate missing embeddings** ? Fix gaps
3. **Lower threshold to 0.50** ? Test
4. **Increase TopK to 10** ? Test
5. **Try again** ? Should work now

See full debugging guide: `VECTOR_SEARCH_DEBUGGING_TOOLKIT.md`
