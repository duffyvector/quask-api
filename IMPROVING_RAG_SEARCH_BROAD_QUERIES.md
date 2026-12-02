# Improving RAG Search: "Windows" vs "Vinyl Windows"

## The Problem

```
Query: "Windows"
Result: ? No chunks found

Query: "Vinyl Windows"
Result: ? Finds relevant chunks
```

**Why?** Your chunks contain "Vinyl Windows" but the query "Windows" alone has lower semantic similarity (maybe 0.45-0.55 vs 0.75+).

---

## Root Causes

### 1. **Similarity Threshold Too High**
Current: `SimilarityThreshold = 0.6f` (60% match required)

- "Vinyl Windows" query: 0.75 similarity ? (above 0.60)
- "Windows" query: 0.52 similarity ? (below 0.60)

### 2. **Query Too Vague**
"Windows" is generic - could mean:
- Browser windows
- Computer windows
- Window panes
- Replacement windows (your product)

The embedding model has trouble understanding context.

### 3. **Chunk Content Mismatch**
If your chunks lead with brand names or qualifiers:
```
"Vinyl Windows provide excellent insulation..."
```

A query for just "Windows" might score lower than "Vinyl Windows".

---

## Solutions (Ranked by Effectiveness)

## Solution 1: Lower Similarity Threshold ???

**Most Effective & Easiest**

Change in `WebChatAgentExecutor.cs`:

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        var input = new FindSimilarChunksInput
        {
            SearchText = searchText,
            DatasetId = datasetId,
            TopK = 5,
            SimilarityThreshold = 0.50f  // ? Changed from 0.60
        };

        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
        return results ?? new List<KnowledgeChunkDto>();
    }
    catch (Exception ex)
    {
        Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
        return new List<KnowledgeChunkDto>();
    }
}
```

**Impact:**
```
"Windows" query: 0.52 similarity
Threshold: 0.50
Result: ? NOW FOUND (0.52 >= 0.50)
```

**Recommended Values:**

| Threshold | Sensitivity | Trade-off |
|-----------|-------------|-----------|
| 0.70 | Conservative | Only very relevant |
| 0.60 | Balanced | Current setting |
| 0.50 | Aggressive | More matches |
| 0.40 | Very Aggressive | Lots of noise |

**Best for your case:** Start with 0.50-0.55

---

## Solution 2: Increase TopK Results ???

Maybe "Windows" matches but isn't in top 5.

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        var input = new FindSimilarChunksInput
        {
            SearchText = searchText,
            DatasetId = datasetId,
            TopK = 15,  // ? Changed from 5
            SimilarityThreshold = 0.6f
        };

        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
        return results ?? new List<KnowledgeChunkDto>();
    }
    catch (Exception ex)
    {
        Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
        return new List<KnowledgeChunkDto>();
    }
}
```

**Example:**
```
Query: "Windows"
Matches found: 20 chunks between 0.45-0.75 similarity
TopK=5: Returns positions 1-5 (maybe missing windows content)
TopK=15: Returns positions 1-15 (likely includes windows content)
```

---

## Solution 3: Improve Chunk Content (Re-Chunk) ????

**Most Effective Long-Term**

The issue might be that "Windows" appears only in combination with qualifiers. Add standalone chunks:

**Current chunks:**
```
"Vinyl Windows provide excellent insulation..."
"Wood Windows offer classic aesthetics..."
"Fiberglass Windows are durable..."
```

**Better chunks (after re-chunking):**
```
"Windows - Our product line includes vinyl, wood, and fiberglass options"
"Vinyl Windows provide excellent insulation..."
"Wood Windows offer classic aesthetics..."
"Fiberglass Windows are durable..."
"Replacement Windows available in three materials..."
```

**How to do this:**

1. Edit your website to add summary sections:
   ```html
   <h2>Windows Products</h2>
   <p>We offer replacement windows in vinyl, wood, and fiberglass materials.</p>
   ```

2. Re-crawl the website
3. Recalculate embeddings
4. Test search

---

## Solution 4: Query Expansion (Best UX) ????

**Transform vague queries into specific ones**

Add preprocessing to user queries:

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        // Expand vague queries
        var expandedSearchText = ExpandQuery(searchText, datasetId);
        
        var input = new FindSimilarChunksInput
        {
            SearchText = expandedSearchText,
            DatasetId = datasetId,
            TopK = 5,
            SimilarityThreshold = 0.6f
        };

        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
        return results ?? new List<KnowledgeChunkDto>();
    }
    catch (Exception ex)
    {
        Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
        return new List<KnowledgeChunkDto>();
    }
}

private string ExpandQuery(string query, Guid datasetId)
{
    // Map vague terms to more specific ones
    var queryLower = query.ToLower().Trim();
    
    if (queryLower == "windows" || queryLower == "window")
    {
        return "replacement windows vinyl wood fiberglass";
    }
    
    if (queryLower == "doors" || queryLower == "door")
    {
        return "replacement doors entry patio sliding";
    }
    
    if (queryLower == "warranty" || queryLower == "guarantee")
    {
        return "warranty coverage protection guarantee";
    }
    
    return query;  // Return original if no expansion needed
}
```

**Example:**
```
User Query: "Windows"
Expanded to: "replacement windows vinyl wood fiberglass"
Result: ? Matches much better!

User Query: "Vinyl Windows"
Expanded to: "replacement windows vinyl wood fiberglass" (or same)
Result: ? Still works great
```

---

## Solution 5: Add Context to Dataset (System Prompt) ???

Configure the dataset's system prompt to guide Claude:

In your Dataset configuration, set:
```
SystemPrompt: "You are a helpful customer service assistant for replacement windows and doors. 
When users ask general questions like 'windows', they are asking about our replacement window products 
which come in vinyl, wood, and fiberglass materials. Help them understand their options."
```

Claude will use this context to improve responses even with vague queries.

---

## Solution 6: Hybrid Search (Advanced) ?????

**Combine vector search with keyword search**

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        // Vector search
        var vectorResults = await VectorSearch(datasetId, searchText);
        
        // Keyword search (fallback for vague queries)
        var keywordResults = await KeywordSearch(datasetId, searchText);
        
        // Combine and deduplicate
        var combined = vectorResults
            .Concat(keywordResults)
            .DistinctBy(x => x.Id)
            .Take(5)
            .ToList();
        
        return combined;
    }
    catch (Exception ex)
    {
        Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
        return new List<KnowledgeChunkDto>();
    }
}

private async Task<List<KnowledgeChunkDto>> VectorSearch(Guid datasetId, string searchText)
{
    var input = new FindSimilarChunksInput
    {
        SearchText = searchText,
        DatasetId = datasetId,
        TopK = 5,
        SimilarityThreshold = 0.5f  // Lower threshold
    };
    
    return await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
}

private async Task<List<KnowledgeChunkDto>> KeywordSearch(Guid datasetId, string searchText)
{
    // Fallback: search by keyword in text
    var keywords = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(k => k.Length > 3)  // Only significant words
        .ToList();
    
    return await _knowledgeChunksAppService.GetAll(new GetAllKnowledgeChunksInput
    {
        DatasetNameFilter = datasetId.ToString(),
        ChunkTextFilter = searchText,  // Exact text search
        MaxResultCount = 5
    }).ContinueWith(t => t.Result.Items.ToList());
}
```

---

## Recommended Action Plan

### Immediate (5 minutes)
? **Lower threshold to 0.50**
```csharp
SimilarityThreshold = 0.50f  // From 0.60
```

Test: Query "Windows" should now work

### Short-Term (15 minutes)
? **Add query expansion**
```csharp
private string ExpandQuery(string query, Guid datasetId)
{
    if (query.ToLower() == "windows")
        return "replacement windows vinyl wood fiberglass";
    return query;
}
```

### Medium-Term (1 day)
? **Improve chunk content**
- Add summary chunks to website
- Re-crawl
- Recalculate embeddings

### Long-Term (Ongoing)
? **Monitor and adjust**
- Track which queries fail
- Add expansions as needed
- Fine-tune threshold based on results

---

## Quick Comparison

| Solution | Effort | Effectiveness | Latency Impact |
|----------|--------|----------------|----------------|
| Lower Threshold | 1 min | ??? | None |
| Increase TopK | 1 min | ?? | Slight |
| Query Expansion | 15 min | ???? | None |
| Better Chunks | 1 hour | ????? | None |
| Hybrid Search | 1 hour | ????? | Slight |
| System Prompt | 5 min | ??? | None |

---

## Testing Strategy

### Test 1: Current State
```
Query: "Windows"
Result: 0 chunks ?
```

### Test 2: After Lowering Threshold
```
Query: "Windows"
Result: 3 chunks ?
```

### Test 3: After Query Expansion
```
Query: "Windows"
Expanded: "replacement windows vinyl wood fiberglass"
Result: 5 chunks ?
```

### Test 4: After Better Chunks
```
Query: "Windows"
Result: 5+ chunks with high relevance ???
```

---

## Code to Implement Now

### Step 1: Lower Threshold

In `WebChatAgentExecutor.cs`:

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        var input = new FindSimilarChunksInput
        {
            SearchText = searchText,
            DatasetId = datasetId,
            TopK = 5,
            SimilarityThreshold = 0.50f  // ? Changed
        };

        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
        return results ?? new List<KnowledgeChunkDto>();
    }
    catch (Exception ex)
    {
        Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
        return new List<KnowledgeChunkDto>();
    }
}
```

### Step 2: Add Query Expansion (Optional but Recommended)

Add method to same file:

```csharp
private string ExpandQuery(string query, Guid datasetId)
{
    var queryLower = query.ToLower().Trim();
    
    return queryLower switch
    {
        "windows" or "window" => "replacement windows vinyl wood fiberglass",
        "doors" or "door" => "replacement doors entry sliding patio",
        "warranty" or "guarantee" => "warranty coverage protection guarantee",
        "price" or "cost" or "pricing" => "price cost pricing value investment",
        "installation" or "install" => "installation install professional service",
        _ => query
    };
}
```

Then use in SearchKnowledgeAsync:

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        var expandedText = ExpandQuery(searchText, datasetId);
        
        var input = new FindSimilarChunksInput
        {
            SearchText = expandedText,  // ? Use expanded query
            DatasetId = datasetId,
            TopK = 5,
            SimilarityThreshold = 0.50f
        };

        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
        return results ?? new List<KnowledgeChunkDto>();
    }
    catch (Exception ex)
    {
        Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
        return new List<KnowledgeChunkDto>();
    }
}
```

---

## Expected Results

### Before Changes
```
"windows" ? 0 results
"vinyl windows" ? 5 results
"warranty" ? 0 results
"limited lifetime warranty" ? 5 results
```

### After Changes (Threshold + Expansion)
```
"windows" ? 5 results ?
"vinyl windows" ? 5 results ?
"warranty" ? 5 results ?
"limited lifetime warranty" ? 5 results ?
```

---

## Monitoring

Add logging to track search effectiveness:

```csharp
Logger.Info($"Query: '{searchText}' ? Expanded: '{expandedText}' ? Found: {results.Count} chunks (threshold: {threshold})");
```

Check logs to identify patterns:
- Which queries have poor coverage?
- Which need expansion?
- What's the average similarity score?

---

## Summary

| Problem | Solution | Implementation |
|---------|----------|-----------------|
| "Windows" not found | Lower threshold | Change 0.60 ? 0.50 |
| Vague queries fail | Query expansion | Add ExpandQuery() method |
| Broad terms missed | Better chunks | Re-chunk content |
| Both solutions combined | Hybrid search | Combine vector + keyword |

**Do this NOW:**
1. Change threshold to 0.50
2. Test "Windows" query
3. Add query expansion if needed
4. Monitor results

Your search will improve dramatically! ??
