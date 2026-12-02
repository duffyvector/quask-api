# Vision Mask Agent - Metadata-Driven Architecture

## Goal
Make Vision Mask Agent completely **prompt-driven and metadata-agnostic**, so:
- ? No hardcoded object types (window, door, etc.)
- ? All detection driven by Dataset SystemPrompt
- ? Results structured abstractly (not window-specific)
- ? Easily extensible for any use case
- ? Response DTOs remain generic and reusable

## Current State vs Desired State

### BEFORE (Current - Hardcoded)
```csharp
// In VisionMaskAgentExecutor.cs
private List<string> windowTags = new[] { "window", "glass", "pane" };

if (tags?.Any(t => windowTags.Any(w => t.Contains(w))) ?? false)
{
    // Hardcoded for windows only!
}
```

**Problem:** 
- Only works for windows
- Need to modify code to detect doors, trees, cars, etc.
- Not maintainable or extensible

### AFTER (Desired - Metadata-Driven)
```csharp
// In VisionMaskAgentExecutor.cs
// Read detection keywords from Dataset.SystemPrompt or Configuration
var detectionKeywords = ExtractDetectionKeywordsFromPrompt(dataset.SystemPrompt);

// Generic filtering based on prompt
var relevantTags = tags.Where(tag => 
    detectionKeywords.Any(keyword => 
        tag.Contains(keyword, StringComparison.OrdinalIgnoreCase)
    )
).ToList();
```

**Benefits:**
- Works for ANY object type
- Change detection by changing prompt
- No code modification needed
- Completely extensible

## Architecture: Prompt-Driven Detection

### 1. Dataset Configuration (User Controls)
```sql
-- Same dataset record, different prompts for different tasks

-- Dataset 1: Window Detection
INSERT INTO Datasets (
    Id, Name, AgentType, SystemPrompt, AIModel, TenantId
)
VALUES (
    NEWID(),
    'Window Detective',
    'VisionMask',
    'Analyze this image for WINDOWS. Look for: window, glass pane, sash, casement, dormer, bay window, frame, pane. Return all window-related features and their characteristics.',
    'claude-opus-4-20250514',
    1
);

-- Dataset 2: Door Detection (Same code, different prompt!)
INSERT INTO Datasets (
    Id, Name, AgentType, SystemPrompt, AIModel, TenantId
)
VALUES (
    NEWID(),
    'Door Detective',
    'VisionMask',
    'Analyze this image for DOORS. Look for: door, entrance, gate, doorway, sliding door, french door, frame, threshold. Return all door-related features.',
    'claude-opus-4-20250514',
    1
);

-- Dataset 3: Vegetation Detection
INSERT INTO Datasets (
    Id, Name, AgentType, SystemPrompt, AIModel, TenantId
)
VALUES (
    NEWID(),
    'Landscape Analyzer',
    'VisionMask',
    'Analyze this image for VEGETATION. Look for: tree, bush, shrub, plant, hedge, lawn, grass, foliage, canopy. Return all vegetation types and locations.',
    'claude-opus-4-20250514',
    1
);
```

### 2. Prompt Parsing (Code Extracts Intent)
```csharp
public class PromptAnalyzer
{
    /// <summary>
    /// Extracts the object detection intent from the dataset prompt
    /// Supports multiple formats for flexibility
    /// </summary>
    public DetectionIntent AnalyzePrompt(string systemPrompt)
    {
        var intent = new DetectionIntent
        {
            OriginalPrompt = systemPrompt,
            Keywords = new List<string>(),
            PrimaryTarget = null,
            Characteristics = new List<string>()
        };

        if (string.IsNullOrWhiteSpace(systemPrompt))
            return intent;

        // Method 1: Explicit markers
        // "Analyze this image for WINDOWS. Look for: window, glass, pane..."
        var forMatch = Regex.Match(
            systemPrompt,
            @"for\s+([A-Z]+)\.",
            RegexOptions.IgnoreCase
        );
        if (forMatch.Success)
        {
            intent.PrimaryTarget = forMatch.Groups[1].Value.ToLowerInvariant();
        }

        // Method 2: Extract keywords after "Look for:"
        var lookForMatch = Regex.Match(
            systemPrompt,
            @"Look for:\s*([^.]+)",
            RegexOptions.IgnoreCase
        );
        if (lookForMatch.Success)
        {
            var keywordString = lookForMatch.Groups[1].Value;
            intent.Keywords = keywordString
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(k => k.Trim().ToLowerInvariant())
                .Where(k => !string.IsNullOrEmpty(k))
                .ToList();
        }

        // Method 3: Extract common characteristics
        var charMatch = Regex.Match(
            systemPrompt,
            @"characteristics?.*?:\s*([^.]+)",
            RegexOptions.IgnoreCase
        );
        if (charMatch.Success)
        {
            intent.Characteristics = charMatch.Groups[1].Value
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim())
                .ToList();
        }

        return intent;
    }
}

public class DetectionIntent
{
    public string OriginalPrompt { get; set; }
    public string PrimaryTarget { get; set; }
    public List<string> Keywords { get; set; }
    public List<string> Characteristics { get; set; }
}
```

### 3. Abstract Response DTOs (Not Windows-Specific)
```csharp
// In AgentResponseDto.cs - Make it completely generic

/// <summary>
/// Abstract DTO for any type of visual detection/masking analysis
/// Not specific to windows, doors, or any particular object type
/// </summary>
public class VisionMaskResponseDto : AgentResponseDto
{
    /// <summary>
    /// Image being analyzed (URL in blob storage)
    /// </summary>
    public string ImageUrl { get; set; }

    /// <summary>
    /// Detected features/objects matching the detection intent
    /// Abstract - can be windows, doors, trees, people, etc.
    /// </summary>
    public List<DetectedFeatureDto> DetectedFeatures { get; set; }

    /// <summary>
    /// Comprehensive metadata about the analysis
    /// Includes what was looked for, what was found, confidence levels
    /// </summary>
    public AnalysisMetadataDto AnalysisMetadata { get; set; }

    /// <summary>
    /// Raw JSON from Azure Vision API for debugging
    /// </summary>
    public string RawJsonAnalysis { get; set; }

    /// <summary>
    /// How long the analysis took
    /// </summary>
    public long ProcessingTimeMs { get; set; }
}

/// <summary>
/// Generic feature detection result
/// Replaces "MaskObject" - no hardcoded assumptions about what feature is detected
/// </summary>
public class DetectedFeatureDto
{
    /// <summary>
    /// Unique ID for this detection
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// What was detected (e.g., "window", "door", "tree", "person")
    /// Derived from Vision API, not hardcoded
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// How confident the API is (0-1 scale)
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Spatial location if available (bounding box)
    /// May be empty for architectural features
    /// </summary>
    public BoundingBoxDto BoundingBox { get; set; }

    /// <summary>
    /// Additional properties specific to this detection
    /// E.g., for windows: { "type": "sash", "material": "glass" }
    /// E.g., for doors: { "type": "sliding", "status": "open" }
    /// </summary>
    public Dictionary<string, object> Properties { get; set; } = new();

    /// <summary>
    /// Which image in multi-image analysis
    /// </summary>
    public int ImageIndex { get; set; } = 0;

    /// <summary>
    /// How this feature relates to detection intent
    /// E.g., "direct_match", "synonym", "semantic"
    /// </summary>
    public string MatchType { get; set; }
}

/// <summary>
/// Comprehensive metadata about the vision analysis
/// Tells story of what was analyzed and what was found
/// </summary>
public class AnalysisMetadataDto
{
    /// <summary>
    /// What the analysis was looking for
    /// From dataset.SystemPrompt parsing
    /// </summary>
    public DetectionIntentDto DetectionIntent { get; set; }

    /// <summary>
    /// All tags returned by Azure Vision
    /// Not filtered - complete set for transparency
    /// </summary>
    public List<string> AllDetectedTags { get; set; }

    /// <summary>
    /// Tags matching detection intent
    /// Filtered based on prompt keywords
    /// </summary>
    public List<string> MatchingTags { get; set; }

    /// <summary>
    /// Tags NOT matching intent but still present
    /// Useful for context
    /// </summary>
    public List<string> ContextualTags { get; set; }

    /// <summary>
    /// Natural language description of image
    /// Provides context even if tags don't mention intent
    /// </summary>
    public string ImageDescription { get; set; }

    /// <summary>
    /// Count of features by type
    /// E.g., { "window": 4, "door": 1 }
    /// </summary>
    public Dictionary<string, int> FeatureCountsByType { get; set; }

    /// <summary>
    /// Overall analysis confidence
    /// Computed from detection quality
    /// </summary>
    public float AnalysisConfidence { get; set; }

    /// <summary>
    /// Image dimensions
    /// </summary>
    public int ImageHeight { get; set; }
    public int ImageWidth { get; set; }

    /// <summary>
    /// Which visual features were requested from Azure
    /// For audit trail
    /// </summary>
    public List<string> RequestedVisualFeatures { get; set; }

    /// <summary>
    /// Detection method used
    /// E.g., "semantic_tags", "objects_with_bounding_box", "natural_language"
    /// </summary>
    public string DetectionMethod { get; set; }
}

public class DetectionIntentDto
{
    public string PrimaryTarget { get; set; }
    public List<string> Keywords { get; set; }
    public List<string> Characteristics { get; set; }
    public string Source { get; set; } // "dataset_prompt"
}
```

## Implementation: Refactored VisionMaskAgentExecutor

### Key Changes
```csharp
public class VisionMaskAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IGenericAgentCacheManager _agentCache;
    private readonly PromptAnalyzer _promptAnalyzer;  // NEW

    public VisionMaskAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IAppConfigurationAccessor appConfigurationAccessor,
        IGenericAgentCacheManager agentCache,
        PromptAnalyzer promptAnalyzer)  // NEW
    {
        _datasetRepository = datasetRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _agentCache = agentCache;
        _promptAnalyzer = promptAnalyzer;
    }

    /// <summary>
    /// Main entry point - completely generic, not windows-specific
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(
        Dataset dataset, 
        string userPrompt, 
        Guid? chatSessionId = null, 
        List<ImageInputDto> images = null)
    {
        try
        {
            if (dataset == null || dataset.AgentType != AgentTypeConsts.VisionMask)
                throw new UserFriendlyException("Dataset not configured for VisionMask agent.");

            if (images == null || images.Count == 0)
                return new VisionMaskResponseDto
                {
                    Success = false,
                    ErrorMessage = "Image data required for analysis.",
                    AgentType = AgentTypeConsts.VisionMask
                };

            // CRITICAL: Parse detection intent from dataset prompt, not hardcoded!
            var detectionIntent = _promptAnalyzer.AnalyzePrompt(dataset.SystemPrompt);
            Logger.Info($"[VisionMask] Detection intent: {detectionIntent.PrimaryTarget}");
            Logger.Info($"[VisionMask] Looking for keywords: {string.Join(", ", detectionIntent.Keywords)}");

            // Route to single or multi-image analysis
            if (images.Count == 1)
            {
                var image = images[0];
                var imageBytes = Convert.FromBase64String(image.ImageBase64);
                return await ExecuteAnalysisAsync(
                    dataset,
                    imageBytes,
                    image.FileName ?? "image",
                    userPrompt,
                    detectionIntent);  // Pass intent
            }
            else
            {
                var imagesToAnalyze = images.Select(img => (
                    Convert.FromBase64String(img.ImageBase64),
                    img.FileName ?? "image"
                )).ToList();
                return await ExecuteMultiAnalysisAsync(
                    dataset,
                    imagesToAnalyze,
                    userPrompt,
                    detectionIntent);  // Pass intent
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"[VisionMask] Execution failed: {ex.Message}", ex);
            return new VisionMaskResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                AgentType = AgentTypeConsts.VisionMask
            };
        }
    }

    /// <summary>
    /// Analyze single image - metadata-driven, not windows-specific
    /// </summary>
    private async Task<VisionMaskResponseDto> ExecuteAnalysisAsync(
        Dataset dataset,
        byte[] imageData,
        string fileName,
        string userPrompt,
        DetectionIntent detectionIntent)
    {
        var startTime = DateTime.UtcNow;

        try
        {
            Logger.Info($"[VisionMask] Analyzing image with intent: {detectionIntent.PrimaryTarget}");

            if (imageData == null || imageData.Length == 0)
                throw new UserFriendlyException("Image data is empty.");

            var imageMediaType = DetectImageMediaType(fileName, imageData);
            if (string.IsNullOrEmpty(imageMediaType))
                throw new UserFriendlyException($"Unsupported image format: {fileName}");

            var imageUrl = string.IsNullOrEmpty(fileName) 
                ? fileName 
                : await UploadImageToBlobStorageAsync(imageData, fileName);

            // Call Azure Vision API
            var visionData = await GetVisionAnalysisAsync(imageUrl);

            // Process results with detection intent (not hardcoded window detection!)
            var result = ProcessVisionResults(
                visionData,
                detectionIntent,  // Use intent for filtering
                fileName);

            var processingTime = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

            return new VisionMaskResponseDto
            {
                Success = true,
                UserPrompt = userPrompt,
                AgentType = AgentTypeConsts.VisionMask,
                ImageUrl = imageUrl,
                DetectedFeatures = result.Features,
                AnalysisMetadata = result.Metadata,
                ProcessingTimeMs = processingTime,
                RawJsonAnalysis = JsonSerializer.Serialize(visionData)
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"[VisionMask] Analysis failed: {ex.Message}", ex);
            return new VisionMaskResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                AgentType = AgentTypeConsts.VisionMask,
                ProcessingTimeMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds
            };
        }
    }

    /// <summary>
    /// Process vision results using detection intent from prompt
    /// Completely generic - works for any object type
    /// </summary>
    private ProcessedVisionResult ProcessVisionResults(
        VisionData visionData,
        DetectionIntent detectionIntent,
        string fileName)
    {
        var result = new ProcessedVisionResult
        {
            Features = new List<DetectedFeatureDto>(),
            Metadata = new AnalysisMetadataDto
            {
                AllDetectedTags = visionData.Tags ?? new List<string>(),
                DetectionIntent = new DetectionIntentDto
                {
                    PrimaryTarget = detectionIntent.PrimaryTarget,
                    Keywords = detectionIntent.Keywords,
                    Characteristics = detectionIntent.Characteristics,
                    Source = "dataset_prompt"
                }
            }
        };

        // Filter tags based on detection intent keywords
        var matchingTags = new List<string>();
        var contextualTags = new List<string>();

        if (visionData.Tags != null)
        {
            foreach (var tag in visionData.Tags)
            {
                var isMatch = detectionIntent.Keywords.Any(keyword =>
                    tag.Contains(keyword, StringComparison.OrdinalIgnoreCase));

                if (isMatch)
                    matchingTags.Add(tag);
                else
                    contextualTags.Add(tag);
            }
        }

        result.Metadata.MatchingTags = matchingTags;
        result.Metadata.ContextualTags = contextualTags;

        // Convert objects to features (if any)
        if (visionData.Objects != null)
        {
            int id = 1;
            foreach (var obj in visionData.Objects)
            {
                var isRelevant = detectionIntent.Keywords.Any(keyword =>
                    obj.Label.Contains(keyword, StringComparison.OrdinalIgnoreCase));

                if (isRelevant)
                {
                    result.Features.Add(new DetectedFeatureDto
                    {
                        Id = id++,
                        Label = obj.Label,
                        Confidence = obj.Confidence,
                        BoundingBox = obj.BoundingBox,
                        MatchType = "direct_match",
                        Properties = new Dictionary<string, object>()
                    });
                }
            }
        }

        // Set metadata
        result.Metadata.ImageDescription = visionData.Description;
        result.Metadata.FeatureCountsByType = result.Features
            .GroupBy(f => f.Label)
            .ToDictionary(g => g.Key, g => g.Count());
        result.Metadata.AnalysisConfidence = CalculateConfidence(result);

        Logger.Info($"[VisionMask] Found {result.Features.Count} matching features");
        Logger.Info($"[VisionMask] Matching tags: {string.Join(", ", matchingTags)}");

        return result;
    }

    private float CalculateConfidence(ProcessedVisionResult result)
    {
        if (result.Features.Count == 0)
            return 0f;

        return result.Features.Average(f => f.Confidence);
    }
}

public class ProcessedVisionResult
{
    public List<DetectedFeatureDto> Features { get; set; }
    public AnalysisMetadataDto Metadata { get; set; }
}
```

## Benefits of This Architecture

| Aspect | Hardcoded Approach | Metadata-Driven |
|--------|---|---|
| **New detection type** | Modify code, test, deploy | Create new dataset with different prompt |
| **Window detection** | Code hardcodes "window" | Prompt mentions "window" |
| **Door detection** | Need new code path | Use same code, different prompt |
| **Maintainability** | Hard | Easy |
| **Extensibility** | Requires development | User-driven |
| **Reusability** | Single purpose | Multi-purpose |

## Configuration Examples

### Window Detection Dataset
```sql
SystemPrompt: 'Analyze for WINDOWS. Look for: window, glass, pane, sash, casement, dormer, frame, pane, aperture'
```

### Door Detection Dataset
```sql
SystemPrompt: 'Analyze for DOORS. Look for: door, entrance, gate, doorway, sliding, french door, threshold'
```

### Furniture Detection Dataset
```sql
SystemPrompt: 'Analyze for FURNITURE. Look for: chair, table, sofa, couch, bed, desk, cabinet, shelving'
```

### Vehicle Detection Dataset
```sql
SystemPrompt: 'Analyze for VEHICLES. Look for: car, truck, bus, motorcycle, bicycle, vehicle, automobile'
```

**All use the EXACT SAME CODE!** ?

## Response Example (Completely Generic)

```json
{
  "success": true,
  "imageUrl": "...",
  "detectedFeatures": [
    {
      "id": 1,
      "label": "window",
      "confidence": 0.93,
      "matchType": "direct_match",
      "properties": {}
    },
    {
      "id": 2,
      "label": "sash window",
      "confidence": 0.87,
      "matchType": "direct_match",
      "properties": {}
    }
  ],
  "analysisMetadata": {
    "detectionIntent": {
      "primaryTarget": "windows",
      "keywords": ["window", "glass", "pane", "sash"],
      "source": "dataset_prompt"
    },
    "allDetectedTags": ["window", "building", "house", ...],
    "matchingTags": ["window", "sash window"],
    "contextualTags": ["building", "house", ...],
    "featureCountsByType": { "window": 2 }
  }
}
```

## Next Steps

1. ? Create `PromptAnalyzer` class
2. ? Refactor `VisionMaskResponseDto` to be generic
3. ? Update `VisionMaskAgentExecutor` to use detection intent
4. ? Remove all hardcoded window references
5. ? Test with different dataset prompts
6. ? Document prompt syntax for users

---

**Result:** Completely metadata-driven, zero hardcoding, infinite extensibility! ??
