# Fixing RAG Search: Code Changes & Configuration

## Most Likely Fix: Lower Similarity Threshold

Your current settings in `WebChatAgentExecutor.cs`:

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    var input = new FindSimilarChunksInput
    {
        SearchText = searchText,
        DatasetId = datasetId,
        TopK = 5,              // ? Return max 5
        SimilarityThreshold = 0.6f  // ? 60% match required
    };

    var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
    return results ?? new List<KnowledgeChunkDto>();
}
```

### Why It Might Fail

```
Your query: "tell me about your Limited Lifetime Warranty"
Website text: "products come with a limited lifetime warranty"

Similarity Score Calculated: 0.55 (55%)
Threshold: 0.60 (60%)
Result: 0.55 < 0.60 ? NOT RETURNED ?
```

---

## Fix #1: Lower the Threshold

**Change:**
```csharp
SimilarityThreshold = 0.6f,  // Current: 60%
```

**To:**
```csharp
SimilarityThreshold = 0.5f,  // New: 50%
```

**Or even:**
```csharp
SimilarityThreshold = 0.55f,  // Middle ground: 55%
```

### Full Updated Code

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
            SimilarityThreshold = 0.55f  // ? Changed from 0.6f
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

## Fix #2: Increase TopK Results

**Change:**
```csharp
TopK = 5,  // Current: max 5 results
```

**To:**
```csharp
TopK = 10,  // New: max 10 results
```

### Why This Helps

Maybe the warranty chunk IS found but at position #6-10, so it gets cut off.

### Full Updated Code

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        var input = new FindSimilarChunksInput
        {
            SearchText = searchText,
            DatasetId = datasetId,
            TopK = 10,              // ? Changed from 5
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

---

## Fix #3: Make it Configurable (Best Practice)

Move settings to configuration so you can adjust without recompiling:

### Add to appsettings.json

```json
{
  "VectorSearch": {
    "TopK": 10,
    "SimilarityThreshold": 0.55
  }
}
```

### Update SearchKnowledgeAsync

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        // Read from configuration
        var topK = int.Parse(_appConfiguration["VectorSearch:TopK"] ?? "5");
        var threshold = float.Parse(_appConfiguration["VectorSearch:SimilarityThreshold"] ?? "0.6");

        var input = new FindSimilarChunksInput
        {
            SearchText = searchText,
            DatasetId = datasetId,
            TopK = topK,                      // ? From config
            SimilarityThreshold = threshold   // ? From config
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

**Advantage:** Change settings in appsettings.json without code change!

---

## Recommended Settings by Use Case

### Conservative (High Quality Only)
```json
{
  "VectorSearch": {
    "TopK": 5,
    "SimilarityThreshold": 0.65
  }
}
```
**Use when:** You want only highly relevant results

### Balanced (Current + Improved)
```json
{
  "VectorSearch": {
    "TopK": 8,
    "SimilarityThreshold": 0.55
  }
}
```
**Use when:** Want good balance of quality and coverage

### Aggressive (Maximum Coverage)
```json
{
  "VectorSearch": {
    "TopK": 15,
    "SimilarityThreshold": 0.50
  }
}
```
**Use when:** Want to find everything related to topic

### Debug (Find Everything)
```json
{
  "VectorSearch": {
    "TopK": 20,
    "SimilarityThreshold": 0.40
  }
}
```
**Use when:** Debugging why content isn't found

---

## What to Change First

### Try This Immediately:

```json
{
  "VectorSearch": {
    "TopK": 10,
    "SimilarityThreshold": 0.50
  }
}
```

This gives you:
- ? More results (10 instead of 5)
- ? Lower threshold (50% instead of 60%)
- ? Should find warranty content

---

## Complete Updated appsettings.json Section

Add this to your `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Default": "..."
  },
  
  "VectorSearch": {
    "TopK": 10,
    "SimilarityThreshold": 0.50,
    "LogSearchDetails": true
  },

  ... rest of your config
}
```

---

## Updated WebChatAgentExecutor with Full Config

```csharp
private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText)
{
    try
    {
        // Read from configuration
        var topK = int.TryParse(_appConfiguration["VectorSearch:TopK"], out var k) ? k : 5;
        var threshold = float.TryParse(_appConfiguration["VectorSearch:SimilarityThreshold"], out var t) ? t : 0.6f;

        Logger.Info($"Searching with TopK={topK}, Threshold={threshold:F2}");

        var input = new FindSimilarChunksInput
        {
            SearchText = searchText,
            DatasetId = datasetId,
            TopK = topK,
            SimilarityThreshold = threshold
        };

        var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
        
        Logger.Info($"Search returned {results?.Count ?? 0} results");
        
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

## Testing Your Changes

### Before Making Changes

Test current search:
```
Query: "tell me about your Limited Lifetime Warranty"
Result: 0 chunks found ?
```

### After Lowering Threshold

Test again:
```
Query: "tell me about your Limited Lifetime Warranty"
Result: 3 chunks found ?
```

### Before & After Logging

Check logs:

**Before:**
```
Step 2: Found 0 relevant chunks
```

**After (with 0.50 threshold):**
```
Step 2: Found 3 relevant chunks
```

---

## Recommendation

1. **First:** Run diagnostic SQL to confirm embeddings exist
2. **Second:** Change threshold to 0.50 (either in code or config)
3. **Third:** Test search again
4. **Fourth:** If working, tune threshold back up (0.55 is good balance)

---

## Code to Add (Do This Now)

**Option A: Quick Code Change (Testing)**

In `WebChatAgentExecutor.cs`, line in SearchKnowledgeAsync:

Change from:
```csharp
SimilarityThreshold = 0.6f
```

To:
```csharp
SimilarityThreshold = 0.5f
```

Then rebuild and test.

**Option B: Configuration-Based (Production)**

1. Add to appsettings.json:
```json
"VectorSearch": {
  "TopK": 10,
  "SimilarityThreshold": 0.55
}
```

2. Update SearchKnowledgeAsync to use config values

3. Test without rebuilding (just restart app)

---

## Verify Changes

After making changes:

1. Rebuild solution
2. Restart application
3. Try search: "Limited Lifetime Warranty"
4. Check logs for: "Found X relevant chunks"
5. Should see chunks returned now!

---

## Summary

| Change | From | To | Impact |
|--------|------|----|----|
| SimilarityThreshold | 0.60 | 0.50 | More results |
| TopK | 5 | 10 | More results |
| Together | - | - | Should find warranty! |

**Do this now:** Change threshold to 0.50, test, report results!
