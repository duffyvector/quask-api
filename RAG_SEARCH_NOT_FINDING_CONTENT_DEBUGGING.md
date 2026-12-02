# RAG Search Debugging: "Limited Lifetime Warranty" Not Found

## Problem Summary
- Content EXISTS on your website
- Search for "tell me about your Limited Lifetime Warranty" returns NOTHING
- This indicates a **semantic matching issue**, not a data issue

---

## Root Causes (in order of likelihood)

### 1. **No Embeddings Calculated** (Most Common)
Even though the text exists, it might not have an embedding vector.

**Check:**
```sql
SELECT COUNT(*) as Total,
       COUNT(CASE WHEN ChunkText LIKE '%Limited Lifetime Warranty%' THEN 1 END) as HasWarrantyText,
       COUNT(CASE WHEN ChunkText LIKE '%Limited Lifetime Warranty%' AND EmbeddingVector IS NOT NULL THEN 1 END) as HasEmbedding
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID';
```

**If HasEmbedding = 0:** Calculate embeddings!
- UI: Knowledge Chunks ? Select ? Calculate Embeddings
- Or: POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset

### 2. **Poor Semantic Match** (Second Most Common)
The query and the content use different vocabulary.

**Your Query:** "tell me about your Limited Lifetime Warranty"
**Website Content:** Might say something like:
- "Lifetime Warranty Coverage"
- "Limited Coverage 10 Years"
- "Warranty Protection Plan"
- "Structural Warranty"

These are semantically similar but might score BELOW 0.60 threshold.

**Example Scores:**
```
"tell me about your Limited Lifetime Warranty"
  vs
  "Products include a limited lifetime structural warranty..." ? 0.78 ? FOUND
  vs
  "10-year limited warranty coverage..." ? 0.62 ? FOUND
  vs
  "Lifetime warranty protection included" ? 0.58 ? NOT FOUND (below 0.60)
```

### 3. **Threshold Too High**
Current: `SimilarityThreshold = 0.6f` (60% match required)

Some relevant chunks might score 0.55-0.59 and get excluded.

### 4. **Chunk Fragmentation**
If "Limited Lifetime Warranty" is split across chunks:
```
Chunk 1: "Our products come with"
Chunk 2: "Limited Lifetime Warranty"
Chunk 3: "covering all defects in..."
```

Chunk 2 alone might not have enough context for good embedding.

### 5. **Different Page Structure**
Text might be in:
- Page title (not crawled properly)
- In a collapsed section
- In a pop-up/modal (might not be crawled)
- In an image (definitely not crawled)

---

## Step-by-Step Debugging

### Step 1: Verify Content Exists

```sql
-- Find chunks containing warranty text
SELECT Id, ChunkIndex, Source,
       LEFT(ChunkText, 200) as Preview,
       CASE WHEN EmbeddingVector IS NULL THEN 'NO' ELSE 'YES' END as HasEmbedding
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID'
  AND (ChunkText LIKE '%Limited%' 
       OR ChunkText LIKE '%Warranty%'
       OR ChunkText LIKE '%Lifetime%')
ORDER BY Source, ChunkIndex;
```

**Expected:** Should show warranty-related chunks

**If returns 0 rows:** Content wasn't crawled properly. Re-crawl the page.

### Step 2: Check for Embeddings

```sql
-- From Step 1 results, check embedding status
SELECT Id, HasEmbedding, COUNT(*) as Count
FROM (
  SELECT Id, 
         CASE WHEN EmbeddingVector IS NULL THEN 'NO' ELSE 'YES' END as HasEmbedding
  FROM KnowledgeChunks
  WHERE DatasetId = 'YOUR_DATASET_ID'
    AND ChunkText LIKE '%Warranty%'
) t
GROUP BY HasEmbedding;
```

**If all say "NO":** Calculate embeddings immediately

### Step 3: Test Similarity Manually

Once embeddings exist, test:

```csharp
// In a test or debug endpoint:

// Get the warrant chunk
var chunk = await db.KnowledgeChunks.FirstOrDefaultAsync(k => 
    k.ChunkText.Contains("Limited Lifetime Warranty"));

// Generate query embedding
var queryEmbedding = await embeddingService.GenerateEmbeddingAsync(
    "tell me about your Limited Lifetime Warranty");

// Calculate similarity
float similarity = CosineSimilarity(queryEmbedding, chunk.EmbeddingVector);

Logger.Info($"Similarity Score: {similarity}");
// Output: 0.62 or 0.58 or 0.92?
```

**If < 0.60:** That's why it wasn't found!

### Step 4: Check Exact Match

Try a simpler, more direct search:

```csharp
// Test with the exact phrase
var input = new FindSimilarChunksInput
{
    SearchText = "Limited Lifetime Warranty",  // Exact phrase
    DatasetId = datasetId,
    TopK = 5,
    SimilarityThreshold = 0.5f  // Lower threshold temporarily
};

var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
Logger.Info($"Found {results.Count} results");
```

**If this finds results:** Threshold is the issue

---

## Solutions

### Solution 1: Calculate Missing Embeddings (URGENT)

**Via API:**
```bash
POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset
Content-Type: application/json

{
  "datasetId": "YOUR_DATASET_GUID",
  "skipExisting": true
}
```

**Then test search again**

### Solution 2: Lower Similarity Threshold

Change in `WebChatAgentExecutor.cs`:

```csharp
// Current:
SimilarityThreshold = 0.6f,

// Try lower:
SimilarityThreshold = 0.55f,  // More results but some might be less relevant

// Or even:
SimilarityThreshold = 0.5f,   // Broadest net
```

### Solution 3: Increase TopK Results

```csharp
// Current:
TopK = 5,

// Try:
TopK = 10,  // Get more results, maybe warranty info is #6-10
```

### Solution 4: Use More Specific Search Terms

Instead of:
```
"tell me about your Limited Lifetime Warranty"
```

Try:
```
"Limited Lifetime Warranty coverage details"
"warranty length coverage"
"structural warranty"
```

Different phrasings might match better.

### Solution 5: Re-Crawl the Website

**Check:** Is the warranty page being crawled?

```sql
-- See what pages were crawled
SELECT DISTINCT Source
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID'
ORDER BY Source;
```

**If warranty page missing:** Re-crawl with:
- Clear existing chunks: YES
- Base URL or override to the warranty page directly

---

## Testing Checklist

- [ ] Run SQL query in Step 1 - do warranty chunks exist?
- [ ] Check HasEmbedding column - are they NULL?
- [ ] If NULL: Calculate embeddings via API
- [ ] If calculated: Lower threshold to 0.55
- [ ] Increase TopK to 10
- [ ] Test search again

---

## Complete Debug Command (Run This)

```sql
DECLARE @DatasetId UNIQUEIDENTIFIER = 'YOUR_DATASET_ID_HERE';

-- Summary
SELECT 
    'Warranty Content Status' as Check,
    COUNT(*) as WarrantyChunks,
    COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbeddings,
    COUNT(CASE WHEN EmbeddingVector IS NULL THEN 1 END) as MissingEmbeddings
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId
  AND (ChunkText LIKE '%Warranty%' OR ChunkText LIKE '%warranty%');

-- Actual warranty chunks
SELECT TOP 10
    ChunkIndex,
    Source,
    LEFT(ChunkText, 150) as Preview,
    CASE WHEN EmbeddingVector IS NULL THEN 'MISSING ?' ELSE 'EXISTS ?' END as EmbeddingStatus
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId
  AND (ChunkText LIKE '%Warranty%' OR ChunkText LIKE '%warranty%')
ORDER BY Source, ChunkIndex;

-- All chunks summary
SELECT 
    'Overall Dataset' as Check,
    COUNT(*) as TotalChunks,
    COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbeddings,
    ROUND(100.0 * COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) / NULLIF(COUNT(*), 0), 1) as EmbeddingPercent
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId;
```

---

## Expected Outcomes

### Scenario A: Chunks Exist, Have Embeddings
```
Result: Chunks have embeddings ?
Action: Lower threshold from 0.60 to 0.55 or 0.50
Then: Test search again
```

### Scenario B: Chunks Exist, NO Embeddings
```
Result: EmbeddingStatus = "MISSING ?" for all warranty chunks
Action: Calculate embeddings IMMEDIATELY
Then: Test search again
```

### Scenario C: NO Warranty Chunks Found
```
Result: Query returns 0 rows
Action: Re-crawl the website
Then: Verify warranty page was crawled
Then: Calculate embeddings
Then: Test search again
```

---

## Real-World Example

**Your Query:**
```
"tell me about your Limited Lifetime Warranty"
```

**Website Text (Example):**
```
"Window replacement products feature a limited lifetime structural 
warranty covering manufacturing defects and material faults. This 
comprehensive warranty protects your investment..."
```

**What Happens:**
1. Query embedding generated
2. Content chunk embedding retrieved
3. Cosine similarity calculated: 0.78 (78% match)
4. Compare to threshold: 0.78 >= 0.60 ? MATCH!
5. Return to Claude with source reference
6. Claude generates response with citation

**If Not Working:**
- Embeddings might be NULL
- Threshold might be 0.70 (too high)
- Content might be phrased very differently
- Content might be in different chunks

---

## Quick Action Plan

1. **RIGHT NOW:**
   ```sql
   SELECT COUNT(*) FROM KnowledgeChunks 
   WHERE ChunkText LIKE '%Limited%Warranty%' 
   AND EmbeddingVector IS NULL;
   ```

2. **If result > 0:**
   - Calculate embeddings via API
   - Wait for completion
   - Try search again

3. **If still not working:**
   - Lower threshold from 0.60 to 0.50
   - Increase TopK from 5 to 10
   - Test again

4. **If STILL not working:**
   - Check what pages were crawled
   - Re-crawl if warranty page missing
   - Recalculate embeddings

---

## Still Not Working?

If you've done all this and it's STILL not working, check:

1. **Inactive chunks?**
   ```sql
   SELECT COUNT(*) FROM KnowledgeChunks
   WHERE ChunkText LIKE '%Warranty%' AND Inactive = 1
   ```

2. **Different dataset?**
   ```sql
   SELECT COUNT(*) FROM KnowledgeChunks
   WHERE ChunkText LIKE '%Warranty%'
   GROUP BY DatasetId
   ```

3. **Embedding service down?**
   ```csharp
   var test = await embeddingService.GenerateEmbeddingAsync("test");
   // If this fails, embedding service has issues
   ```

---

## Log Entries to Watch

When testing the search, check logs for:

```
"Step 1: Searching knowledge base for relevant context..."
"Step 2: Found X relevant chunks"  ? What's X?
"Vector search failed:" ? Any errors?
```

If `Found 0 relevant chunks`, it's a search issue (not data).
If you get an error in logs, share it!

---

## Summary

**Most Likely Cause:** Embeddings not calculated  
**Quick Fix:** Calculate embeddings, lower threshold to 0.55  
**Test:** Run SQL queries above to verify  
**Escalation:** If still failing, re-crawl the page  

**Do these NOW:**
1. Run the diagnostic SQL
2. If missing embeddings: Calculate them
3. Lower threshold to 0.50 temporarily
4. Test the search
5. Share results if still failing
