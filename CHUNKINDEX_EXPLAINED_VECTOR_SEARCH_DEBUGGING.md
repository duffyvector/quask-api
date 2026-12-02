# How ChunkIndex Works & Why RAG Search Might Miss Results

## ChunkIndex Explained

### What It Is
`ChunkIndex` tracks **which chunk this is from the page**, numbered sequentially:
- Chunk 0: First chunk from page
- Chunk 1: Second chunk from page
- Chunk 2: Third chunk from page
- etc.

### What It Does NOT Do
? **ChunkIndex is NOT used for vector search**  
? **ChunkIndex does NOT affect relevance ranking**  
? **ChunkIndex does NOT filter results**  

### What It IS Used For
? Track chunk sequence within a document  
? Reference and debugging  
? Optional filtering in UI  
? Understanding chunk relationships  

---

## How Vector Search Actually Works

```
User Query: "What warranty do you offer?"
    ?
Generate Embedding (via AI service)
    ?
Retrieve ALL chunks with embeddings
    ?
Calculate Cosine Similarity for EACH chunk
    ?
Filter: Keep only similarity >= 0.60 (60% match)
    ?
Sort by similarity (highest first)
    ?
Return top 5 results
```

**ChunkIndex is NOT part of this process!**

---

## Why Your Search Might Miss Results

### Problem 1: No Embeddings Calculated
**Symptom:** Chunks exist but search finds nothing  
**Root Cause:** `EmbeddingVector` is NULL

**Check in SQL:**
```sql
SELECT COUNT(*) as Total, 
       COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbeddings
FROM KnowledgeChunks
WHERE DatasetId = 'your-dataset-id'
```

**Solution:**
```
1. Go to Knowledge Chunks UI
2. Select chunks without embeddings
3. Click "Calculate Embeddings"
4. Wait for completion
5. Try search again
```

### Problem 2: Low Similarity Threshold
**Symptom:** Some relevant chunks are excluded  
**Current:** `similarityThreshold = 0.6f` (60% match minimum)

**Example:**
- Your search: "warranty"
- Chunk content: "Our products include a 10-year warranty..."
- Similarity score: 0.58 (58%)
- **Result:** EXCLUDED (below 60% threshold)

**Solution:** Lower threshold to 0.5 or 0.4

### Problem 3: Chunk Text Too Different from Query
**Symptom:** Search works for some queries but not others  
**Root Cause:** Embedding models find semantic meaning, but:

| Query | Chunk | Match? |
|-------|-------|--------|
| "warranty" | "10-year structural warranty" | ? Good (0.92) |
| "How long?" | "10-year warranty" | ? Maybe (0.65) |
| "What's your return policy?" | "warranty info" | ? No (0.45) |

### Problem 4: Only 5 Results Returned
**Symptom:** You need more results  
**Current:** `topK = 5` (maximum 5 results)

**Solution:** Increase to 10 or 20

### Problem 5: Inactive Chunks Being Skipped
**Symptom:** Chunks exist but aren't searched  
**Code:**
```csharp
.Where(k => k.DatasetId == datasetId && !k.Inactive && k.EmbeddingVector != null)
```

**If chunk.Inactive = true ? SKIPPED**

**Check in SQL:**
```sql
SELECT COUNT(*) FROM KnowledgeChunks 
WHERE Inactive = 1 AND DatasetId = 'your-dataset-id'
```

---

## Search Process in Detail

### Step 1: Get Search Query
```
User: "What warranty do you offer?"
```

### Step 2: Generate Query Embedding
```
Search Embedding = AI_Service.GenerateEmbedding("What warranty do you offer?")
Result: [0.123, 0.456, 0.789, ..., 0.321] // 1536 dimensions
```

### Step 3: Retrieve All Chunks with Embeddings
```sql
SELECT * FROM KnowledgeChunks
WHERE DatasetId = 'xxx' 
  AND Inactive = 0 
  AND EmbeddingVector IS NOT NULL
```

### Step 4: Calculate Similarity for EACH Chunk
```
For each chunk:
  Similarity = CosineSimilarity(SearchEmbedding, ChunkEmbedding)
  
Examples:
  Chunk 0: similarity = 0.92 ? (above 0.60)
  Chunk 1: similarity = 0.58 ? (below 0.60)
  Chunk 2: similarity = 0.87 ? (above 0.60)
```

### Step 5: Filter & Sort
```
Results with similarity >= 0.60:
  [0.92, 0.87, 0.75, 0.72, 0.68]
  
Return top 5:
  [Chunk with 0.92, Chunk with 0.87, ..., Chunk with 0.68]
```

---

## Debugging: Why a Specific Chunk Wasn't Found

### Scenario
```
Search: "replacement windows cost"
Expected chunk: "Replacement windows prices start at $500 per window"
Result: ? NOT FOUND
```

### Check 1: Does Chunk Exist?
```sql
SELECT * FROM KnowledgeChunks
WHERE ChunkText LIKE '%replacement windows%'
  AND ChunkText LIKE '%prices%'
```

**If no results:** Chunk doesn't exist or was deleted

### Check 2: Is Chunk Active?
```sql
SELECT Inactive FROM KnowledgeChunks WHERE Id = 123
```

**If Inactive = 1:** Chunk is marked as inactive

### Check 3: Does Chunk Have Embedding?
```sql
SELECT CASE 
  WHEN EmbeddingVector IS NULL THEN 'NO EMBEDDING'
  WHEN DATALENGTH(EmbeddingVector) = 0 THEN 'EMPTY EMBEDDING'
  ELSE 'HAS EMBEDDING'
END as Status
FROM KnowledgeChunks WHERE Id = 123
```

**If NO EMBEDDING:** Calculate it

### Check 4: Calculate Manual Similarity
```csharp
// Generate embedding for your query
var queryEmbedding = await embeddingService.GenerateEmbeddingAsync("replacement windows cost");

// Get the chunk
var chunk = await knowledgeChunkRepository.GetAsync(123);

// Calculate similarity
float similarity = CosineSimilarity(queryEmbedding, chunk.EmbeddingVector);

Logger.Info($"Similarity: {similarity}"); // 0.58?
```

**If similarity < 0.60:** That's why it wasn't returned!

---

## Solutions

### Solution 1: Calculate Missing Embeddings
```
Backend:
POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset
{
  "datasetId": "your-guid",
  "skipExisting": true
}

Wait for completion...
Then try search again
```

### Solution 2: Lower Similarity Threshold
**Current:** 0.60 (60%)  
**Recommended:** 0.50 (50%) for broader results

```csharp
// In FindSimilarChunksAsync:
var input = new FindSimilarChunksInput
{
    SearchText = searchText,
    DatasetId = datasetId,
    TopK = 5,
    SimilarityThreshold = 0.50f  // ? Change from 0.60
};
```

### Solution 3: Increase TopK Results
**Current:** 5 results  
**Try:** 10 results

```csharp
// In SearchKnowledgeAsync:
var input = new FindSimilarChunksInput
{
    SearchText = searchText,
    DatasetId = datasetId,
    TopK = 10,  // ? Change from 5
    SimilarityThreshold = 0.6f
};
```

### Solution 4: Improve Chunk Quality
**Problem:** Chunks are too small or fragmented

**Better approach:**
- Increase `MaxChars` in chunking config (e.g., 2000 instead of 1000)
- Increase `OverlapChars` for context (e.g., 200 instead of 100)
- Recrawl website with new settings

### Solution 5: Better Index Strategy
Create index on KnowledgeChunks for faster searches:

```sql
-- If not already created:
CREATE INDEX IX_KnowledgeChunks_Dataset_Active_Embedding
ON KnowledgeChunks(DatasetId, Inactive)
WHERE EmbeddingVector IS NOT NULL;
```

---

## ChunkIndex - Actual Uses

### UI Display
```
Knowledge Chunks List:
Source: https://example.com/products
?? Chunk 0: "Product features..."
?? Chunk 1: "Product specifications..."
?? Chunk 2: "Product warranty..."
?? Chunk 3: "Contact info..."
```

### Debugging
```
Query failed for chunk at index 2 of page X
? Look up ChunkIndex = 2
? Check that specific chunk
```

### Optional Filtering
```
"Show only first chunk from each page"
WHERE ChunkIndex = 0
```

### Relationship Tracking
```
"Get context chunks around this one"
SELECT * FROM KnowledgeChunks
WHERE DatasetId = xyz
  AND Source = 'same-url'
  AND ChunkIndex BETWEEN (targetIndex - 1) AND (targetIndex + 1)
```

---

## SQL Diagnostic Query

Run this to understand your search issue:

```sql
-- Count stats
SELECT 
  DatasetId,
  COUNT(*) as Total,
  COUNT(CASE WHEN EmbeddingVector IS NULL THEN 1 END) as NoEmbedding,
  COUNT(CASE WHEN Inactive = 1 THEN 1 END) as Inactive,
  COUNT(CASE WHEN EmbeddingVector IS NOT NULL AND Inactive = 0 THEN 1 END) as Searchable
FROM KnowledgeChunks
GROUP BY DatasetId;

-- Show a sample chunk
SELECT TOP 1 
  Id, 
  ChunkIndex, 
  ChunkText,
  Source,
  Inactive,
  CASE WHEN EmbeddingVector IS NULL THEN 'NULL' ELSE 'HAS VALUE' END as EmbeddingStatus
FROM KnowledgeChunks
WHERE DatasetId = 'your-dataset-id'
  AND Inactive = 0;
```

---

## Performance Impact of ChunkIndex

? **Zero impact on search** - Not used in WHERE clauses or calculations  
? **Minimal storage** - Just an integer (4 bytes per chunk)  
? **Optional filtering** - Can be used for advanced queries  
? **Debugging aid** - Helps understand chunk relationships  

---

## Recommendation

**To improve search results:**

1. **First:** Verify chunks have embeddings
   ```
   Check: SELECT COUNT(*) WHERE EmbeddingVector IS NULL
   ```

2. **Second:** Test similarity with your actual queries
   ```csharp
   var similarity = CosineSimilarity(queryVec, chunkVec);
   Logger.Info($"Similarity: {similarity}");
   ```

3. **Third:** Adjust threshold if needed
   ```csharp
   similarityThreshold = 0.50f  // More results
   ```

4. **Fourth:** Improve chunk quality
   ```
   Increase MaxChars, increase OverlapChars, re-crawl
   ```

---

## Summary

| Factor | Impact on Search | ChunkIndex Related? |
|--------|------------------|-------------------|
| Embedding Vector | ? Critical | ? No |
| Similarity Threshold | ? High | ? No |
| Chunk Text Content | ? Critical | ? No |
| ChunkIndex | ? None | ? Yes |
| Chunk Active Status | ? Critical | ? No |
| Dataset ID | ? Critical | ? No |

**ChunkIndex is metadata, not a search factor!**

If search isn't finding chunks, look at:
- ? Embedding vectors calculated?
- ? Chunk text quality?
- ? Similarity threshold too high?
- ? Enough results requested (TopK)?

Not ChunkIndex!
