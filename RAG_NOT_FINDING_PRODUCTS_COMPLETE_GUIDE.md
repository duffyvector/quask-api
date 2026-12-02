# RAG Not Finding Products - Diagnosis & Solutions

## Understanding the Problem

When you ask "what products do you sell" but the RAG says it doesn't know, even though you've crawled your site, the issue is usually **NOT that you need to manually add entries**.

Instead, one of these is happening:

1. ? **Products page wasn't crawled** (crawler didn't visit it)
2. ? **Text extraction failed** (page was crawled but content not extracted)
3. ? **No embeddings calculated** (chunks exist but can't be searched)
4. ? **Search threshold too high** (chunks exist but don't match query well)
5. ? **Poor chunk quality** (chunks created but don't contain "products" info)

---

## Step-by-Step Diagnosis

### Step 1: Check if Products Page Was Crawled

**In SQL:**
```sql
SELECT DISTINCT Source 
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID'
ORDER BY Source;
```

**Look for:**
- Is your products page in the list? (e.g., `https://example.com/products`)
- How many pages were crawled total?

**If NOT in list:**
- Products page **wasn't crawled** ? Problem is with crawler, not RAG

**If IN list:**
- Crawler worked ? Problem is with search/embeddings

---

### Step 2: Check if Text Was Extracted from Products Page

**In SQL:**
```sql
SELECT 
    Source,
    COUNT(*) as ChunkCount,
    SUM(DATALENGTH(ChunkText)) as TotalBytes
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID' 
  AND Source LIKE '%products%'  -- Adjust pattern to match your URL
GROUP BY Source;
```

**Expected:**
- ChunkCount > 0 (at least some chunks)
- TotalBytes > 1000 (actually has content)

**If ChunkCount = 0:**
- Text extraction failed ? Crawler can't read page content

**If ChunkCount > 0 but small:**
- Maybe page is mostly images/buttons ? legitimately little text

---

### Step 3: Check if Chunks Have Embeddings

**In SQL:**
```sql
SELECT 
    COUNT(*) as Total,
    COUNT(CASE WHEN EmbeddingVector IS NULL THEN 1 END) as NoEmbedding,
    COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbedding
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID' 
  AND Source LIKE '%products%';
```

**Expected:**
- WithEmbedding >= Total * 0.9 (at least 90% have embeddings)

**If WithEmbedding = 0:**
- ? No embeddings calculated ? Run embedding calculation!

---

### Step 4: Test Semantic Matching

**In SQL:**
```sql
SELECT TOP 5
    ChunkText,
    LEFT(ChunkText, 100) as Preview
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID'
  AND Source LIKE '%products%'
  AND ChunkText LIKE '%product%'
ORDER BY ChunkIndex;
```

**Look for:**
- Do chunks contain the word "products" or "what we offer"?
- Is the text actually about your products?

**If text doesn't mention products:**
- Problem is with your website structure/content
- Not an issue with RAG system

---

## Solutions by Scenario

### Scenario 1: Products Page Not Crawled

**Problem:** Crawler never visited the page

**Root Causes:**
- URL not reachable from home page
- Blocked by URL patterns
- Outside allowed hosts
- Too deep (exceeds MaxDepth)

**Solutions:**

**Option A: Override Base URL**
```
POST /api/crawl-website
{
  "datasetId": "YOUR_GUID",
  "baseUrlOverride": "https://example.com/products",  // ? Direct link
  "clearExistingChunks": false
}
```

**Option B: Check Crawl Configuration**
In your dataset's WebChat configuration:
```json
{
  "web": {
    "baseUrl": "https://example.com",
    "maxPages": 50,
    "maxDepth": 3,  // ? How many levels deep?
    "allowedHosts": ["example.com"],
    "allowPatterns": [],  // ? Restrict to certain paths?
    "denyPatterns": ["/admin", "/login"]  // ? Blocking products?
  }
}
```

**Option C: Test Crawler Directly**
```csharp
// In a test endpoint:
var config = new WebCrawlConfig
{
    BaseUrl = "https://example.com/products",  // Start here
    MaxPages = 10,
    MaxDepth = 1  // Only this page
};

var crawled = await webCrawlerService.CrawlWebsiteAsync(
    "https://example.com/products",
    config
);

Logger.Info($"Crawled {crawled.Count} pages");
foreach (var page in crawled)
{
    Logger.Info($"{page.Url}: {page.Content?.Length} chars");
}
```

---

### Scenario 2: Text Extraction Failed

**Problem:** Page crawled but content is empty

**Root Causes:**
- Page is JavaScript-heavy (HtmlAgilityPack can't parse JS-rendered content)
- Content in images/canvas (not text)
- Script blocks content extraction
- Page requires authentication

**Solutions:**

**Option A: Check What Was Extracted**
```sql
SELECT TOP 1
    Source,
    Title,
    LEN(ChunkText) as ContentLength,
    LEFT(ChunkText, 200) as Preview
FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID'
  AND Source LIKE '%products%'
ORDER BY ChunkIndex DESC;
```

**Option B: Manually Add Product Summary**
If page is JavaScript-heavy and extraction fails:

1. Go to Knowledge Chunks UI
2. Add new chunk manually:
   ```
   ChunkText: "Our product line includes vinyl windows, wood windows, fiberglass 
   windows, and replacement doors. Vinyl windows offer low maintenance and energy 
   efficiency. Wood windows provide classic aesthetics. Fiberglass windows are 
   durable and weather-resistant."
   
   Source: "Manual Entry" (or your products page URL)
   SourceType: "Manual"
   ```

3. Calculate embedding for this chunk
4. Test search for "products" ? should find it now

---

### Scenario 3: No Embeddings Calculated

**Problem:** Chunks exist but can't be searched

**Solution: Calculate Embeddings**

**Via API:**
```bash
POST /api/KnowledgeChunks/CalculateEmbeddingsForDataset
Content-Type: application/json

{
  "datasetId": "YOUR_GUID",
  "skipExisting": true
}
```

Wait 5-10 minutes depending on chunk count.

**Then test search again:**
```
Query: "what products do you sell"
Expected: ? Now finds chunks
```

---

### Scenario 4: Search Threshold Too High

**Problem:** Chunks exist and have embeddings, but "products" query doesn't match

**Why?** Your query "what products do you sell" might score 0.45-0.55 similarity, below the 0.50 threshold.

**Solution: Already Fixed! ?**

Your code already has:
- ? Query expansion (transforms "products" to "products options available sell")
- ? Lower threshold (0.50 instead of 0.60)

But verify it's working:

**In logs, you should see:**
```
Found 5 results for query: 'what products do you sell' 
(expanded: 'products options available sell services windows doors')
```

If not seeing expanded query, rebuild app!

---

### Scenario 5: Poor Chunk Quality

**Problem:** Text was extracted but doesn't properly describe products

**Example - Bad Extraction:**
```
"Products Menu Navigation FAQ Contact Support ..."
(mostly navigation, not actual product info)
```

**Solution: Improve Website Structure**

Add a dedicated section to your products page:

```html
<section id="product-overview">
  <h2>Our Products</h2>
  <p>We offer high-quality replacement windows and doors in three materials:</p>
  
  <div>
    <h3>Vinyl Windows</h3>
    <p>Our vinyl windows provide energy efficiency and low maintenance...</p>
  </div>
  
  <div>
    <h3>Wood Windows</h3>
    <p>Classic aesthetic appeal with premium craftsmanship...</p>
  </div>
  
  <div>
    <h3>Fiberglass Windows</h3>
    <p>Durable and weather-resistant construction...</p>
  </div>
</section>
```

Then:
1. Re-crawl with `ClearExistingChunks: true`
2. Recalculate embeddings
3. Test search

---

## Complete Diagnostic Workflow

### Run This SQL to Get Full Picture

```sql
DECLARE @DatasetId UNIQUEIDENTIFIER = 'YOUR_DATASET_ID';

-- 1. How many chunks total?
SELECT 'Total Chunks' as Metric, COUNT(*) as Value
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId;

-- 2. How many pages crawled?
SELECT 'Unique Sources' as Metric, COUNT(DISTINCT Source) as Value
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId AND SourceType = 0;  -- 0 = WebCrawl

-- 3. Do any mention "products"?
SELECT 'Chunks with Products' as Metric, 
       COUNT(*) as Value
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId 
  AND ChunkText LIKE '%product%';

-- 4. How many have embeddings?
SELECT 'Chunks with Embeddings' as Metric, 
       COUNT(*) as Value
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId 
  AND EmbeddingVector IS NOT NULL;

-- 5. Show products-related chunks
SELECT TOP 5
    Source,
    SourceType,
    ChunkIndex,
    CASE WHEN EmbeddingVector IS NULL THEN 'NO' ELSE 'YES' END as HasEmbedding,
    LEFT(ChunkText, 100) as Preview
FROM KnowledgeChunks
WHERE DatasetId = @DatasetId 
  AND (Source LIKE '%product%' OR ChunkText LIKE '%product%')
ORDER BY Source, ChunkIndex;
```

---

## Answer to Your Question

### "Do I just make an entry into the KnowledgeChunk to tell it?"

**Short Answer: NO** (usually)

**You should manually add an entry ONLY if:**
- ? Products page exists on your site
- ? But crawler can't extract the text (JS-heavy, images, etc.)
- ? And you want fast results without fixing the website

**Instead, you should:**
1. ? Verify the crawler reached the page
2. ? Check if text was extracted
3. ? Calculate embeddings if needed
4. ? Test with lower threshold

**If crawler genuinely can't read it:**
- Fix website structure (add text descriptions)
- OR manually add summary chunks for key products
- OR override base URL to point directly to products page

---

## Quick Action Plan

1. **Run diagnostic SQL above** ? Understand what's happening
2. **Identify root cause** ? Use scenarios above
3. **Apply fix** ? Based on which scenario matches
4. **Test search** ? Query "what products do you sell"
5. **Verify logs** ? Look for query expansion in logs

---

## Do NOT Manually Add Entries Unless:

? Crawler can't access the page (blocked, authentication required)  
? Page is 100% JavaScript (no static HTML content)  
? Embeddings calculation is broken  
? Search threshold permanently broken  

---

## Manual Entry Method (If Necessary)

**Only if crawler genuinely can't get the content:**

1. Go to **Knowledge Chunks** page
2. Click **"Create New"**
3. Fill in:
   ```
   Dataset: Your dataset
   ChunkText: "Our products include vinyl windows, wood windows, 
              fiberglass windows, and replacement doors..."
   Source: "https://example.com/products" (or "Manual Entry")
   SourceType: "Manual"
   ```
4. Save
5. Go back to chunk, click **"Calculate Embedding"**
6. Test search: "what products do you sell" ? should work now

---

## Summary

| Issue | Solution | Manual Entry? |
|-------|----------|---------------|
| Page not crawled | Override base URL | NO |
| Text not extracted | Add to website, re-crawl | YES (only if needed) |
| No embeddings | Calculate embeddings | NO |
| Threshold too high | Already fixed in code | NO |
| Poor chunk quality | Improve website text | NO (fix source first) |

**90% of the time the answer is: Run embeddings calculation, not manual entries!** ??
