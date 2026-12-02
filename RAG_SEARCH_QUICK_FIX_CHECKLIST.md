# Quick Checklist: "Limited Lifetime Warranty" Not Found

## Diagnostic Steps (Do These in Order)

### ? Step 1: Does the Content Exist?
```sql
SELECT COUNT(*) 
FROM KnowledgeChunks 
WHERE ChunkText LIKE '%Limited%Warranty%'
  AND DatasetId = 'YOUR_DATASET_ID';
```
- ? If > 0: Content exists, go to Step 2
- ? If 0: Content wasn't crawled, RE-CRAWL

### ? Step 2: Do the Chunks Have Embeddings?
```sql
SELECT COUNT(*) as NoEmbedding
FROM KnowledgeChunks 
WHERE ChunkText LIKE '%Limited%Warranty%'
  AND DatasetId = 'YOUR_DATASET_ID'
  AND EmbeddingVector IS NULL;
```
- ? If 0: All have embeddings, go to Step 3
- ? If > 0: CALCULATE EMBEDDINGS NOW

### ? Step 3: Is Threshold Too High?
```csharp
// Try lower threshold
SimilarityThreshold = 0.50f,  // Instead of 0.60
```
- ? Test search after changing
- If works: Keep at 0.50

### ? Step 4: Not Finding Anything?
```csharp
// Increase results
TopK = 10,  // Instead of 5
```
- ? Maybe warranty is #6-10

---

## Most Likely Issues (Ranked)

1. **?? No Embeddings Calculated**
   - Fix: POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset

2. **?? Threshold 0.60 Too High**
   - Fix: Change to 0.50 in WebChatAgentExecutor.cs

3. **?? TopK = 5 Too Small**
   - Fix: Change to 10 in WebChatAgentExecutor.cs

4. **?? Different Wording on Site**
   - Fix: Try searching "warranty" instead of full phrase

5. **?? Content Not Crawled**
   - Fix: Re-crawl with ClearExistingChunks = true

6. **?? Wrong Dataset**
   - Fix: Verify correct DatasetId in API call

---

## 5-Minute Fix

```
1. Run SQL Step 1 (does content exist?)
2. Run SQL Step 2 (has embeddings?)
3. If no embeddings: Calculate them
4. Change threshold: 0.60 ? 0.50
5. Test search
```

---

## Try These Searches

If exact search fails, try simpler searches:

| Search Query | Expected Match |
|--------------|----------------|
| "Limited Lifetime Warranty" | Exact phrase |
| "warranty" | General (might find it) |
| "limited lifetime" | Partial phrase |
| "how long is warranty" | Question |
| "what warranty" | Question |

One of these should work!

---

## If All Else Fails

Share these outputs:

1. **SQL Step 1 result:** _____ chunks found
2. **SQL Step 2 result:** _____ missing embeddings
3. **Current Threshold:** 0.60 or changed?
4. **Current TopK:** 5 or changed?
5. **Error message:** (if any in logs)

---

## Do This NOW

```sql
SELECT COUNT(*) as WarrantyChunks,
       COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbeddings
FROM KnowledgeChunks 
WHERE ChunkText LIKE '%Limited%Warranty%'
  AND DatasetId = 'YOUR_DATASET_ID';
```

**Report back:**
- How many chunks found?
- How many have embeddings?
