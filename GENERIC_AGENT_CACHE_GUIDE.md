# Using Generic Cache Manager Across Multiple Agents

## Overview

The `GenericAgentCacheManager` provides a reusable caching system for ANY agent type:
- Image editing agents
- Image generation agents  
- Report agents
- Web chat agents
- Custom agents

## How It Works

### Simple Pattern for Any Agent

```csharp
// 1. Inject the cache manager
public class MyAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IGenericAgentCacheManager _agentCache;
    
    public MyAgentExecutor(IGenericAgentCacheManager agentCache)
    {
        _agentCache = agentCache;
    }
}

// 2. Generate cache key from inputs
var cacheKey = _agentCache.GenerateCacheKey(
    "ImageEdit",           // Agent type
    imageData,             // Input 1 (binary)
    editingPrompt,         // Input 2 (text)
    referenceImage);       // Input 3 (binary)

// 3. Check cache
var cached = await _agentCache.GetCachedResultAsync(cacheKey);
if (cached != null)
{
    return MapCachedToResult(cached);
}

// 4. Process normally
var result = await ProcessRequest(...);

// 5. Store in cache
var cacheItem = new GenericAgentCacheItem
{
    ResultData = result.ImageBase64,
    QualityScore = result.QualityScore,
    Confidence = result.Confidence,
    Description = "Image edited successfully",
    Metadata = new Dictionary<string, object> { ... },
    ProcessingTimeMs = stopwatch.ElapsedMilliseconds
};

await _agentCache.SetCachedResultAsync(
    "ImageEdit",    // Agent type
    cacheItem,      // The cached data
    imageData, editingPrompt, referenceImage);  // Same inputs as step 2
```

---

## Usage Examples by Agent Type

### ImageEdit Agent

```csharp
// Cache key includes: image bytes + prompt + reference image
var cacheKey = _agentCache.GenerateCacheKey(
    "ImageEdit",
    imageData,
    editingInstructions,
    referenceImageData);
```

### ImageGeneration Agent

```csharp
// Cache key includes: prompt only
var cacheKey = _agentCache.GenerateCacheKey(
    "ImageGen",
    prompt,
    imageSize,  // Could include image size
    modelName); // Could include model
```

### Report Agent

```csharp
// Cache key includes: report parameters
var cacheKey = _agentCache.GenerateCacheKey(
    "Report",
    reportType,
    startDate,
    endDate,
    filters);
```

### WebChat Agent

```csharp
// Cache key includes: conversation context
var cacheKey = _agentCache.GenerateCacheKey(
    "WebChat",
    userMessage,
    conversationId,
    context);
```

---

## Key Differences from ImageEdit-Only Cache

### ImageEdit Cache (Specific)
```csharp
// Only works with image editing
_imageCacheManager.GenerateCacheKey(imageData, prompt, reference)
```

### Generic Cache (Universal)
```csharp
// Works with ANY data type, ANY agent
_agentCache.GenerateCacheKey("AgentName", input1, input2, input3, ...)
```

---

## Supported Input Types

The generic cache automatically handles:

```csharp
// Binary data (images, files)
byte[] imageData = ...
_agentCache.GenerateCacheKey("ImageEdit", imageData);

// Text data
string prompt = "Make it red"
_agentCache.GenerateCacheKey("ImageGen", prompt);

// Numbers
int size = 1024
_agentCache.GenerateCacheKey("ImageGen", prompt, size);

// Long numbers
long timestamp = DateTime.UtcNow.Ticks
_agentCache.GenerateCacheKey("Report", startDate, timestamp);

// Mixed
_agentCache.GenerateCacheKey("MyAgent", imageData, prompt, 42, "config");
```

---

## Monitoring Multiple Agents

```csharp
// Get statistics for specific agent
var editStats = await _agentCache.GetStatisticsAsync("ImageEdit");
Console.WriteLine($"ImageEdit hit rate: {editStats.HitRate:F1}%");

var genStats = await _agentCache.GetStatisticsAsync("ImageGen");
Console.WriteLine($"ImageGen hit rate: {genStats.HitRate:F1}%");

var reportStats = await _agentCache.GetStatisticsAsync("Report");
Console.WriteLine($"Report hit rate: {reportStats.HitRate:F1}%");
```

---

## Comparison: Specific vs Generic

| Feature | ImageEdit Cache | Generic Cache |
|---------|-----------------|---------------|
| **Scope** | ImageEdit only | Any agent |
| **Setup** | Specific fields | Generic inputs |
| **Flexibility** | Image-focused | Universal |
| **Reusability** | No | Yes |
| **Code duplication** | Multiple managers | Single manager |
| **Type safety** | Strong | Loose |

---

## Should You Keep ImageEdit Cache or Switch to Generic?

### Keep ImageEdit Cache If:
- ? Image editing is your primary use case
- ? You want type-safe operations
- ? You prefer explicit field names
- ? Image-specific features matter

### Switch to Generic Cache If:
- ? You need caching for multiple agents
- ? You want to DRY up your code
- ? Flexibility is more important than type safety
- ? You plan to add more agents

### Recommended Approach: Hybrid

```csharp
// Keep ImageEdit cache for specialized behavior
public class ImageEditAgentExecutor
{
    private readonly IImageEditCacheManager _imageCacheManager;  // Specific
    // ... specific image edit logic ...
}

// Use generic cache for other agents
public class ImageGenerationAgentExecutor
{
    private readonly IGenericAgentCacheManager _agentCache;  // Generic
    // ... generic image generation logic ...
}

public class ReportAgentExecutor
{
    private readonly IGenericAgentCacheManager _agentCache;  // Generic
    // ... generic report logic ...
}
```

---

## Migration Path (If You Want to Consolidate)

### Step 1: Keep Both Running (No Conflicts)
```csharp
// ImageEdit uses specific cache
_imageCacheManager.GenerateCacheKey(...)

// New agents use generic cache
_agentCache.GenerateCacheKey("ImageGen", ...)
```

### Step 2: Refactor ImageEdit to Generic (Later)
```csharp
// Replace ImageEdit manager with generic
public class ImageEditAgentExecutor
{
    private readonly IGenericAgentCacheManager _agentCache;
    
    public void Execute()
    {
        // Same inputs work with generic cache
        var key = _agentCache.GenerateCacheKey("ImageEdit", imageData, prompt, reference);
    }
}
```

### Step 3: Unified Monitoring
```csharp
// Monitor all agents from one place
var stats = new Dictionary<string, AgentCacheStatistics>();
foreach (var agent in new[] { "ImageEdit", "ImageGen", "Report", "WebChat" })
{
    stats[agent] = await _agentCache.GetStatisticsAsync(agent);
}
```

---

## Database Caching (Future Enhancement)

If you want to add database durability later:

```csharp
// Create DB entity
public class AgentCacheEntry : Entity<Guid>
{
    public string AgentType { get; set; }
    public string CacheKey { get; set; }
    public string ResultData { get; set; }
    public Dictionary<string, object> Metadata { get; set; }
    public float QualityScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int AccessCount { get; set; }
}

// Repository for querying
public interface IAgentCacheRepository : IRepository<AgentCacheEntry, Guid>
{
    Task<AgentCacheEntry> GetByCacheKeyAsync(string cacheKey);
    Task<IList<AgentCacheEntry>> GetByAgentTypeAsync(string agentType);
    Task<IList<AgentCacheEntry>> GetExpiredAsync();
}

// Enhanced cache manager
public class GenericAgentCacheManagerWithDB : IGenericAgentCacheManager
{
    private readonly ICacheManager _cacheManager;
    private readonly IAgentCacheRepository _dbRepository;
    
    // Check Redis first, then database, then API
    public async Task<GenericAgentCacheItem> GetCachedResultAsync(string cacheKey)
    {
        // 1. Try Redis (fast)
        var cached = await GetFromRedisAsync(cacheKey);
        if (cached != null) return cached;
        
        // 2. Try Database (slower)
        var dbEntry = await _dbRepository.GetByCacheKeyAsync(cacheKey);
        if (dbEntry != null)
        {
            // Restore to Redis for future requests
            await SetToRedisAsync(cacheKey, dbEntry);
            return ConvertToItem(dbEntry);
        }
        
        // 3. Cache miss
        return null;
    }
}
```

---

## Best Practices

### 1. Use Consistent Agent Type Names
```csharp
// Good - consistent naming
"ImageEdit", "ImageGen", "Report", "WebChat"

// Bad - inconsistent
"image_edit", "ImageGeneration", "reports", "WebChatAgent"
```

### 2. Include All Relevant Inputs
```csharp
// Good - includes everything that affects output
_agentCache.GenerateCacheKey("ImageEdit", imageData, prompt, referenceImage);

// Bad - missing reference image
_agentCache.GenerateCacheKey("ImageEdit", imageData, prompt);
```

### 3. Order Inputs Consistently
```csharp
// Always use same order for same agent
// Request 1
var key1 = _agentCache.GenerateCacheKey("ImageEdit", imageData, prompt, reference);

// Request 2 (same agent)
var key2 = _agentCache.GenerateCacheKey("ImageEdit", imageData, prompt, reference);
// key1 == key2 ?
```

### 4. Monitor Statistics
```csharp
// Check cache health regularly
var stats = await _agentCache.GetStatisticsAsync("ImageEdit");
if (stats.HitRate < 50%)
{
    Logger.Warn($"Low cache hit rate for ImageEdit: {stats.HitRate:F1}%");
}
```

---

## Summary

| Aspect | Details |
|--------|---------|
| **Scope** | Works with any agent type |
| **Inputs** | Binary, text, numbers, mixed |
| **Speed** | Redis (50-100ms) |
| **Durability** | Optional DB extension |
| **Setup** | Single manager, multiple agents |
| **Monitoring** | Per-agent statistics |

**Next Step**: Decide whether to use generic cache for new agents or keep ImageEdit-specific.
