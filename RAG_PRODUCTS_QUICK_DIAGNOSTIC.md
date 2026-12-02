# Quick Diagnosis: Why Isn't RAG Finding Your Products?

## Run This SQL Now

Replace `YOUR_DATASET_ID` with your actual dataset GUID:

```sql
DECLARE @DatasetId UNIQUEIDENTIFIER = 'YOUR_DATASET_ID';

PRINT '=== RAG PRODUCTS SEARCH DIAGNOSIS ===';
PRINT '';

-- Test 1: Do chunks exist?
PRINT 'TEST 1: Chunks in Database';
SELECT 
    COUNT(*) as TotalChunks,
    COUNT(DISTINCT Source) as UniquePages,
    MIN(LastIndexedAt) as FirstIndexed,
    MAX(LastIndexedAt) as LastIndexed
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId;

PRINT '';

-- Test 2: Any products-related chunks?
PRINT 'TEST 2: Chunks Mentioning "Products"';
SELECT COUNT(*) as ProductChunks
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId 
  AND (ChunkText LIKE '%product%' 
       OR ChunkText LIKE '%offer%'
       OR ChunkText LIKE '%sell%');

PRINT '';

-- Test 3: Do they have embeddings?
PRINT 'TEST 3: Chunks with Embeddings';
SELECT 
    COUNT(*) as HasEmbeddings,
    COUNT(CASE WHEN EmbeddingVector IS NULL THEN 1 END) as MissingEmbeddings
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId;

PRINT '';

-- Test 4: Show sample chunks
PRINT 'TEST 4: Sample Chunks (first 3)';
SELECT TOP 3
    Source,
    ChunkIndex,
    CASE WHEN EmbeddingVector IS NULL THEN 'NO' ELSE 'YES' END as HasEmbedding,
    LEFT(ChunkText, 80) as Preview
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId
ORDER BY Source, ChunkIndex;

PRINT '';

-- Test 5: Product page specifically
PRINT 'TEST 5: Chunks from Products Page';
SELECT 
    COUNT(*) as Count,
    SUM(DATALENGTH(ChunkText)) as TotalSize
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId 
  AND Source LIKE '%product%';
```

---

## Interpret Results

### Result 1: TotalChunks = 0
```
? PROBLEM: No chunks in database
?? FIX: Crawler never ran or failed silently
? Run crawl again: POST /api/crawl-website
```

### Result 2: ProductChunks = 0 (but TotalChunks > 0)
```
? PROBLEM: No chunks about products
?? FIX: Either:
  a) Products page wasn't crawled
  b) Text wasn't extracted from products page
? Try: Override base URL to products page directly
? Or: Manually add product summary
```

### Result 3: HasEmbeddings = 0 (but chunks exist)
```
? PROBLEM: Chunks exist but not searchable
?? FIX: Calculate embeddings!
? POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset
? Wait 5-10 minutes
? Test search again
```

### Result 4: All tests pass (?) but search still fails
```
? PROBLEM: Data is good, search is failing
?? FIX: Threshold or expansion issue (but already fixed!)
? Rebuild application
? Restart service
? Test search again
```

---

## Then Test Your Search

**After diagnosing and fixing, test with:**

Query: `"what products do you sell"`

Expected behavior:
```
Logs show:
"Found 5 results for query: 'what products do you sell' 
(expanded: 'products options available sell services windows doors')"

Response includes:
"We offer vinyl windows, wood windows, fiberglass windows, 
and replacement doors..."
```

---

## Still Doesn't Work?

Check these in order:

1. **Did you restart the application?**
   - Changes to code require restart
   - Configuration changes usually require restart

2. **Are logs showing query expansion?**
   - If not, rebuild solution
   - Then restart

3. **Does the chunk actually exist?**
   - Run SQL to verify
   - Search for exact phrase from chunk: "vinyl windows"
   - If that works but "products" doesn't, threshold issue

4. **Is embeddings service working?**
   - Try manual calculation
   - Check logs for errors
   - Verify API key configured

5. **Is it a different dataset?**
   - Easy mistake!
   - Check which dataset you're querying
   - Verify chunks are in that dataset

---

## One-Minute Debug Checklist

- [ ] Run diagnostic SQL above
- [ ] Check: TotalChunks > 0? ?
- [ ] Check: ProductChunks > 0? ?  
- [ ] Check: HasEmbeddings > 0? ?
- [ ] Restarted app after code changes? ?
- [ ] Trying new query (not cached)? ?
- [ ] Correct dataset? ?

If all ? but still failing ? See "Still Doesn't Work?" above

---

## The Answer to Your Question

**"Do I just make an entry into KnowledgeChunk?"**

### ? Don't do this first!

### ? Do this first:

1. Verify chunks from crawl exist
2. Verify they have embeddings
3. Verify query expansion is working
4. Test search

### ? Only manually add IF:

- Crawler genuinely can't read your products page
- Pages are 100% JavaScript
- Content is in images/videos (not text)
- AND you need results immediately

### Otherwise:

Fix the root cause (usually missing embeddings calculation)

---

## Manual Entry Method (Last Resort)

**If you absolutely need to add manually:**

```
POST /api/KnowledgeChunks
{
  "datasetId": "YOUR_GUID",
  "chunkText": "We offer replacement windows in three materials: 
               vinyl, wood, and fiberglass. We also provide 
               replacement doors including entry, patio, and 
               sliding doors. All products come with our 
               limited lifetime warranty.",
  "source": "https://example.com/products",
  "sourceType": "Manual"
}
```

Then calculate embedding for this chunk.

Then test search.

---

## Bottom Line

90% of issues = **Missing embeddings calculation**

Not = "I need to manually add this"

**Run the diagnostic SQL. It will tell you exactly what's wrong!** ??
