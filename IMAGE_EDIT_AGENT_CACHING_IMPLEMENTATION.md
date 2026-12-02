# Complete Implementation Example

This file shows the EXACT code changes needed to integrate caching into the ImageEditAgentExecutor.

## File: ImageEditAgentExecutor.cs

### Step 1: Add Cache Manager to Constructor

**BEFORE:**
```csharp
private readonly IRepository<Dataset, Guid> _datasetRepository;
private readonly IConfigurationRoot _appConfiguration;

public ImageEditAgentExecutor(
    IRepository<Dataset, Guid> datasetRepository,
    IAppConfigurationAccessor appConfigurationAccessor)
{
    _datasetRepository = datasetRepository;
    _appConfiguration = appConfigurationAccessor.Configuration;
}
```

**AFTER:**
```csharp
private readonly IRepository<Dataset, Guid> _datasetRepository;
private readonly IConfigurationRoot _appConfiguration;
private readonly IImageEditCacheManager _imageCacheManager;  // ? ADD THIS

public ImageEditAgentExecutor(
    IRepository<Dataset, Guid> datasetRepository,
    IAppConfigurationAccessor appConfigurationAccessor,
    IImageEditCacheManager imageCacheManager)  // ? ADD THIS PARAMETER
{
    _datasetRepository = datasetRepository;
    _appConfiguration = appConfigurationAccessor.Configuration;
    _imageCacheManager = imageCacheManager;  // ? ADD THIS LINE
}
```

---

### Step 2: Add Cache Check to `EditImageWithAzureFoundryAsync`

**Location**: Top of the method, right after input validation

**INSERT THIS CODE:**
```csharp
private async Task<ImageEditResult> EditImageWithAzureFoundryAsync(
    byte[] imageData,
    byte[] referenceImageData,
    string editingInstructions,
    string imageUrl,
    Dataset dataset)
{
    var startTime = DateTime.UtcNow;

    try
    {
        Logger.Info("Calling Azure Foundry FLUX.2 Pro API for single image editing");

        // ???????????????????????????????????????????????????????????
        // ? CACHE CHECK: Add this section before API config check   ?
        // ???????????????????????????????????????????????????????????
        
        // Generate cache key from image data and prompt
        var cacheKey = _imageCacheManager.GenerateCacheKey(
            imageData, 
            editingInstructions, 
            referenceImageData);
        
        Logger.Info($"Generated cache key: {cacheKey}");
        
        // Check if we have a cached result
        if (!string.IsNullOrEmpty(cacheKey))
        {
            var cachedResult = await _imageCacheManager.GetCachedResultAsync(cacheKey);
            if (cachedResult != null)
            {
                Logger.Info("? CACHE HIT - Using cached image edit result");
                Logger.Info($"  Original cache timestamp: {cachedResult.CreatedAt:O}");
                Logger.Info($"  Original processing time: {cachedResult.ProcessingTimeMs}ms");
                
                return new ImageEditResult
                {
                    EditedImageBase64 = cachedResult.EditedImageBase64,
                    EditedImageUrl = cachedResult.EditedImageUrl,
                    QualityScore = cachedResult.QualityScore,
                    Confidence = cachedResult.Confidence,
                    EditDescription = $"[CACHED] {cachedResult.EditDescription}",
                    Metadata = cachedResult.Metadata,
                    RawApiResponse = cachedResult.RawApiResponse
                };
            }
        }

        Logger.Info("? CACHE MISS - Proceeding with Azure Foundry API call");
        
        // ???????????????????????????????????????????????????????????
        // ? Continue with existing code...                           ?
        // ???????????????????????????????????????????????????????????

        var apiEndpoint = _appConfiguration["AzureFoundry:Flux2Pro:Endpoint"];
        var apiKey = _appConfiguration["AzureFoundry:Flux2Pro:ApiKey"];

        // ... rest of existing method code ...
```

---

### Step 3: Add Cache Storage After Successful API Call

**Location**: Right before the `return new ImageEditResult` statement

**REPLACE THIS:**
```csharp
            return new ImageEditResult
            {
                EditedImageBase64 = editedImageBase64,
                EditedImageUrl = editedImageUrl,
                QualityScore = 0.92f,
                Confidence = 0.95f,
                EditDescription = $"Image edited via Azure Foundry FLUX.2 Pro: {editingInstructions}",
                Metadata = new Dictionary<string, object>
                {
                    { "api", "azure_foundry_flux2pro" },
                    { "model", "flux.2-pro" },
                    { "endpoint", apiEndpoint }
                },
                RawApiResponse = responseContent
            };
```

**WITH THIS:**
```csharp
            var editResult = new ImageEditResult
            {
                EditedImageBase64 = editedImageBase64,
                EditedImageUrl = editedImageUrl,
                QualityScore = 0.92f,
                Confidence = 0.95f,
                EditDescription = $"Image edited via Azure Foundry FLUX.2 Pro: {editingInstructions}",
                Metadata = new Dictionary<string, object>
                {
                    { "api", "azure_foundry_flux2pro" },
                    { "model", "flux.2-pro" },
                    { "endpoint", apiEndpoint }
                },
                RawApiResponse = responseContent
            };

            // ???????????????????????????????????????????????????????????
            // ? CACHE STORAGE: Add this section                         ?
            // ???????????????????????????????????????????????????????????
            
            var processingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;
            
            // Cache the result for future identical requests
            if (!string.IsNullOrEmpty(cacheKey))
            {
                try
                {
                    var cacheItem = new ImageEditCacheItem
                    {
                        EditedImageBase64 = editResult.EditedImageBase64,
                        EditedImageUrl = editResult.EditedImageUrl,
                        QualityScore = editResult.QualityScore,
                        Confidence = editResult.Confidence,
                        EditDescription = editResult.EditDescription,
                        Metadata = editResult.Metadata,
                        RawApiResponse = editResult.RawApiResponse,
                        ProcessingTimeMs = processingTime,
                        IsTwoReferenceEdit = false
                    };

                    await _imageCacheManager.SetCachedResultAsync(
                        imageData,
                        editingInstructions,
                        cacheItem,
                        referenceImageData);

                    Logger.Info($"? Result cached with key: {cacheKey}");
                    Logger.Info($"  Cached processing time: {processingTime}ms");
                }
                catch (Exception cacheEx)
                {
                    Logger.Warn($"Failed to cache result (non-critical): {cacheEx.Message}");
                    // Don't fail the entire operation if caching fails
                }
            }

            return editResult;
```

---

### Step 4: Apply Same Pattern to Two-Reference Method

**Location**: `EditImageWithAzureFoundryTwoReferenceAsync`

**At the top** (after existing validations):
```csharp
// Generate cache key including reference image
var cacheKey = _imageCacheManager.GenerateCacheKey(
    baseImageData, 
    editingInstructions, 
    referenceImageData);  // ? Note: Include reference image

Logger.Info($"Generated cache key for two-reference edit: {cacheKey}");

// Check cache (works same as single-reference)
if (!string.IsNullOrEmpty(cacheKey))
{
    var cachedResult = await _imageCacheManager.GetCachedResultAsync(cacheKey);
    if (cachedResult != null)
    {
        Logger.Info("? CACHE HIT - Using cached two-reference edit result");
        
        return new ImageEditResult
        {
            EditedImageBase64 = cachedResult.EditedImageBase64,
            EditedImageUrl = cachedResult.EditedImageUrl,
            QualityScore = cachedResult.QualityScore,
            Confidence = cachedResult.Confidence,
            EditDescription = $"[CACHED] {cachedResult.EditDescription}",
            Metadata = cachedResult.Metadata,
            RawApiResponse = cachedResult.RawApiResponse
        };
    }
}

Logger.Info("? CACHE MISS - Proceeding with two-reference API call");
```

**At the end** (before return):
```csharp
// Cache the two-reference result
if (!string.IsNullOrEmpty(cacheKey))
{
    try
    {
        var cacheItem = new ImageEditCacheItem
        {
            EditedImageBase64 = editResult.EditedImageBase64,
            EditedImageUrl = editResult.EditedImageUrl,
            QualityScore = editResult.QualityScore,
            Confidence = editResult.Confidence,
            EditDescription = editResult.EditDescription,
            Metadata = editResult.Metadata,
            RawApiResponse = editResult.RawApiResponse,
            ProcessingTimeMs = processingTime,
            IsTwoReferenceEdit = true,  // ? Mark as two-reference
            ReferenceImageHash = _imageCacheManager.GenerateCacheKey(
                referenceImageData, 
                "reference_image")
        };

        await _imageCacheManager.SetCachedResultAsync(
            baseImageData,
            editingInstructions,
            cacheItem,
            referenceImageData);

        Logger.Info($"? Two-reference result cached with key: {cacheKey}");
    }
    catch (Exception cacheEx)
    {
        Logger.Warn($"Failed to cache two-reference result (non-critical): {cacheEx.Message}");
    }
}

return editResult;
```

---

## Add Using Statement

**At the top of ImageEditAgentExecutor.cs**, add:
```csharp
using vectorapp.Configuration.Caching;
```

---

## Summary of Changes

| File | Lines | Change |
|------|-------|--------|
| ImageEditAgentExecutor.cs | 1 | Add `IImageEditCacheManager` field |
| ImageEditAgentExecutor.cs | 1 | Add parameter to constructor |
| ImageEditAgentExecutor.cs | 1 | Initialize field in constructor |
| ImageEditAgentExecutor.cs | 1 | Add using statement |
| EditImageWithAzureFoundryAsync | 25 | Add cache check (top) |
| EditImageWithAzureFoundryAsync | 30 | Add cache storage (bottom) |
| EditImageWithAzureFoundryTwoReferenceAsync | 25 | Add cache check (top) |
| EditImageWithAzureFoundryTwoReferenceAsync | 35 | Add cache storage (bottom) |

**Total additions**: ~120 lines of code  
**Time to implement**: 15-20 minutes  
**Performance gain**: 99% faster for repeated edits

---

## Testing Your Implementation

### Test 1: Cache Miss ? API Call
```csharp
var result1 = await executor.ExecuteImageEditAsync(
    dataset,
    "Change door to green",
    null,
    new List<ImageInputDto> { new ImageInputDto { ImageBase64 = imageBase64 } });
    
// Expected: Logs show "Cache MISS" and API call
// Time: ~45 seconds
```

### Test 2: Cache Hit ? Instant Response
```csharp
var result2 = await executor.ExecuteImageEditAsync(
    dataset,
    "Change door to green",  // Same prompt
    null,
    new List<ImageInputDto> { new ImageInputDto { ImageBase64 = imageBase64 } });  // Same image
    
// Expected: Logs show "Cache HIT" and cached result
// Time: <100ms
```

### Test 3: Different Prompt ? Cache Miss
```csharp
var result3 = await executor.ExecuteImageEditAsync(
    dataset,
    "Change door to blue",   // Different prompt!
    null,
    new List<ImageInputDto> { new ImageInputDto { ImageBase64 = imageBase64 } });
    
// Expected: Logs show "Cache MISS" (different prompt = different cache key)
// Time: ~45 seconds
```

---

## Production Deployment Checklist

- [ ] Code integrated and tested locally
- [ ] Build passes without errors
- [ ] All three test cases pass (above)
- [ ] Logging shows cache hits/misses
- [ ] Redis connection verified in production
- [ ] Monitor cache hit rate for first week
- [ ] Document for operations team
- [ ] Add to release notes

---

**Status**: Ready to implement  
**Complexity**: Low  
**Risk**: Minimal (caching is optional, API still called if cache fails)  
**ROI**: High (99% faster for repeated operations)
