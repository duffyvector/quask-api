# Vision Mask Agent - Metadata-Driven Implementation Guide

## Overview
This guide walks through implementing a completely metadata-driven Vision Mask Agent where all detection logic is driven by the Dataset's SystemPrompt, not hardcoded.

## Step 1: Create PromptAnalyzer Service

This service will parse Dataset SystemPrompt to extract detection intent.

**File:** `src/vectorapp.Application/Configuration/Agents/PromptAnalyzer.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Analyzes Dataset SystemPrompt to extract detection intent
/// Enables metadata-driven object detection without hardcoded logic
/// 
/// Supported prompt formats:
/// 1. "Analyze for WINDOWS. Look for: window, glass, pane, sash..."
/// 2. "Find DOORS in this image. Keywords: door, entrance, gate..."
/// 3. "Detect TREES. Characteristics: foliage, trunk, canopy..."
/// </summary>
public class PromptAnalyzer
{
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

        // Method 1: Extract primary target from "for XXXX" pattern
        // Example: "Analyze for WINDOWS."
        var forMatch = Regex.Match(
            systemPrompt,
            @"(?:for|find|detect|analyze)\s+([A-Z][A-Za-z\s]*?)(?:\.|,)",
            RegexOptions.IgnoreCase
        );
        if (forMatch.Success)
        {
            intent.PrimaryTarget = forMatch.Groups[1].Value.Trim().ToLowerInvariant();
        }

        // Method 2: Extract keywords after "Look for:" or "Keywords:"
        var keywordPatterns = new[] { @"Look for:\s*([^.]+)", @"Keywords?:\s*([^.]+)" };
        foreach (var pattern in keywordPatterns)
        {
            var keywordMatch = Regex.Match(systemPrompt, pattern, RegexOptions.IgnoreCase);
            if (keywordMatch.Success)
            {
                var keywordString = keywordMatch.Groups[1].Value;
                var keywords = keywordString
                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(k => k.Trim().ToLowerInvariant())
                    .Where(k => !string.IsNullOrEmpty(k))
                    .ToList();

                if (keywords.Any())
                {
                    intent.Keywords = keywords;
                    break;
                }
            }
        }

        // Method 3: Extract characteristics
        var charMatch = Regex.Match(
            systemPrompt,
            @"Characteristics?:\s*([^.]+)",
            RegexOptions.IgnoreCase
        );
        if (charMatch.Success)
        {
            var charString = charMatch.Groups[1].Value;
            intent.Characteristics = charString
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim())
                .Where(c => !string.IsNullOrEmpty(c))
                .ToList();
        }

        // Fallback: If no keywords extracted but prompt is specific, use primary target as keyword
        if (!intent.Keywords.Any() && !string.IsNullOrEmpty(intent.PrimaryTarget))
        {
            intent.Keywords.Add(intent.PrimaryTarget.Split(' ').First());
        }

        return intent;
    }

    /// <summary>
    /// Validates that a prompt has sufficient detection instructions
    /// </summary>
    public bool IsValidDetectionPrompt(string systemPrompt)
    {
        if (string.IsNullOrWhiteSpace(systemPrompt))
            return false;

        var intent = AnalyzePrompt(systemPrompt);
        return !string.IsNullOrEmpty(intent.PrimaryTarget) || intent.Keywords.Any();
    }

    /// <summary>
    /// Generates a human-readable summary of detection intent
    /// </summary>
    public string SummarizeIntent(DetectionIntent intent)
    {
        if (intent == null)
            return "No detection intent";

        var parts = new List<string>();

        if (!string.IsNullOrEmpty(intent.PrimaryTarget))
            parts.Add($"Target: {intent.PrimaryTarget}");

        if (intent.Keywords.Any())
            parts.Add($"Keywords: {string.Join(", ", intent.Keywords)}");

        if (intent.Characteristics.Any())
            parts.Add($"Characteristics: {string.Join(", ", intent.Characteristics)}");

        return string.Join(" | ", parts);
    }
}

/// <summary>
/// Represents the detection intent extracted from a prompt
/// </summary>
public class DetectionIntent
{
    /// <summary>
    /// Full original prompt text
    /// </summary>
    public string OriginalPrompt { get; set; }

    /// <summary>
    /// Primary object being detected
    /// E.g., "windows", "doors", "trees", "people"
    /// Extracted from pattern: "Analyze for [PRIMARY_TARGET]"
    /// </summary>
    public string PrimaryTarget { get; set; }

    /// <summary>
    /// Keywords to match against detected tags
    /// E.g., ["window", "glass", "pane", "sash"]
    /// Used to filter Azure Vision tags
    /// </summary>
    public List<string> Keywords { get; set; }

    /// <summary>
    /// Characteristics to look for
    /// E.g., ["transparent", "reflective", "architectural"]
    /// Can be used for enhanced filtering
    /// </summary>
    public List<string> Characteristics { get; set; }
}
```

## Step 2: Update Response DTOs (Generic, Not Windows-Specific)

**File:** `src/vectorapp.Application.Shared/Configuration/Dtos/AgentResponseDto.cs`

Add these new DTOs to the file:

```csharp
/// <summary>
/// Generic vision detection/masking response DTO
/// Works for windows, doors, trees, people, or any detectable object
/// No hardcoded assumptions about what's being detected
/// </summary>
public class VisionMaskResponseDto : AgentResponseDto
{
    /// <summary>
    /// URL to analyzed image
    /// </summary>
    public string ImageUrl { get; set; }

    /// <summary>
    /// Generic detected features matching the detection intent
    /// Could be windows, doors, vehicles, etc. - determined by prompt
    /// </summary>
    public List<DetectedFeatureDto> DetectedFeatures { get; set; } = new();

    /// <summary>
    /// Comprehensive metadata about the vision analysis
    /// Tells complete story of what was analyzed and what was found
    /// </summary>
    public AnalysisMetadataDto AnalysisMetadata { get; set; }

    /// <summary>
    /// Raw JSON response from Azure Vision API
    /// Useful for debugging and transparency
    /// </summary>
    public string RawJsonAnalysis { get; set; }

    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingTimeMs { get; set; }
}

/// <summary>
/// Generic detected feature/object
/// Replaces hardcoded "MaskObject" with abstract representation
/// </summary>
public class DetectedFeatureDto
{
    /// <summary>
    /// Unique identifier within this analysis
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// What was detected (e.g., "window", "door", "tree")
    /// Comes from Azure Vision API, not hardcoded
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Confidence score (0-1)
    /// From Azure Vision API
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Spatial location (bounding box)
    /// May be null for architectural/integrated features
    /// </summary>
    public BoundingBoxDto BoundingBox { get; set; }

    /// <summary>
    /// Feature-specific properties
    /// E.g., for windows: { "type": "sash", "material": "glass" }
    /// E.g., for doors: { "type": "sliding", "open": true }
    /// Empty dictionary if no properties
    /// </summary>
    public Dictionary<string, object> Properties { get; set; } = new();

    /// <summary>
    /// Which image this was found in (for multi-image analysis)
    /// </summary>
    public int ImageIndex { get; set; } = 0;

    /// <summary>
    /// How this feature matched the detection intent
    /// Values: "keyword_match", "synonym", "semantic", "contextual"
    /// </summary>
    public string MatchType { get; set; }
}

/// <summary>
/// Comprehensive metadata about vision analysis
/// Documents what was analyzed and what was found
/// </summary>
public class AnalysisMetadataDto
{
    /// <summary>
    /// Detection intent extracted from prompt
    /// Shows what the analysis was looking for
    /// </summary>
    public DetectionIntentDto DetectionIntent { get; set; }

    /// <summary>
    /// ALL tags returned by Azure Vision
    /// Unfiltered - complete set for transparency
    /// </summary>
    public List<string> AllDetectedTags { get; set; } = new();

    /// <summary>
    /// Tags matching detection intent keywords
    /// Subset of AllDetectedTags that match what we're looking for
    /// </summary>
    public List<string> MatchingTags { get; set; } = new();

    /// <summary>
    /// Tags NOT matching intent but present in image
    /// Useful for understanding image context
    /// </summary>
    public List<string> ContextualTags { get; set; } = new();

    /// <summary>
    /// Natural language description of entire image
    /// From Azure Vision API
    /// </summary>
    public string ImageDescription { get; set; }

    /// <summary>
    /// Count of detected features by type
    /// E.g., { "window": 4, "door": 1, "window frame": 2 }
    /// </summary>
    public Dictionary<string, int> FeatureCountsByType { get; set; } = new();

    /// <summary>
    /// Overall analysis confidence
    /// Computed from detected features' confidence scores
    /// </summary>
    public float AnalysisConfidence { get; set; }

    /// <summary>
    /// Image dimensions
    /// </summary>
    public int ImageHeight { get; set; }
    public int ImageWidth { get; set; }

    /// <summary>
    /// Which visual features were requested from Azure Vision
    /// E.g., ["Objects", "Tags", "Description"]
    /// For audit trail and transparency
    /// </summary>
    public List<string> RequestedVisualFeatures { get; set; } = new();

    /// <summary>
    /// How detection was performed
    /// E.g., "semantic_tags", "objects_with_bounding_box", "natural_language"
    /// </summary>
    public string DetectionMethod { get; set; }

    /// <summary>
    /// Summary of analysis results
    /// Human-readable
    /// E.g., "Found 4 windows and 1 door"
    /// </summary>
    public string Summary { get; set; }
}

/// <summary>
/// Detection intent extracted from Dataset SystemPrompt
/// Documents what the analysis was looking for
/// </summary>
public class DetectionIntentDto
{
    /// <summary>
    /// Primary object type being detected
    /// E.g., "windows", "doors", "trees"
    /// </summary>
    public string PrimaryTarget { get; set; }

    /// <summary>
    /// Keywords used to filter tags
    /// E.g., ["window", "glass", "pane"]
    /// </summary>
    public List<string> Keywords { get; set; } = new();

    /// <summary>
    /// Characteristics to identify
    /// E.g., ["transparent", "reflective"]
    /// </summary>
    public List<string> Characteristics { get; set; } = new();

    /// <summary>
    /// Source of this intent
    /// Always "dataset_prompt" for VisionMask agent
    /// </summary>
    public string Source { get; set; } = "dataset_prompt";
}

/// <summary>
/// Generic bounding box for detected features
/// </summary>
public class BoundingBoxDto
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }

    public double CenterX => X + (Width / 2.0);
    public double CenterY => Y + (Height / 2.0);
    public double Area => Width * Height;
}
```

## Step 3: Update VisionMaskAgentExecutor

**File:** `src/vectorapp.Application/Configuration/Agents/VisionMaskAgentExecutor.cs`

Key changes:
1. Inject `PromptAnalyzer`
2. Extract detection intent from dataset prompt
3. Use intent for filtering (not hardcoded "window" tags)
4. Return generic `DetectedFeatureDto` objects
5. Populate comprehensive metadata

```csharp
public class VisionMaskAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IGenericAgentCacheManager _agentCache;
    private readonly PromptAnalyzer _promptAnalyzer;  // ADD THIS

    public VisionMaskAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IAppConfigurationAccessor appConfigurationAccessor,
        IGenericAgentCacheManager agentCache,
        PromptAnalyzer promptAnalyzer)  // ADD THIS
    {
        _datasetRepository = datasetRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _agentCache = agentCache;
        _promptAnalyzer = promptAnalyzer;  // INITIALIZE
    }

    public bool CanExecute(string agentType)
    {
        return agentType == AgentTypeConsts.VisionMask;
    }

    /// <summary>
    /// Execute - completely generic, driven by dataset prompt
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
                    ErrorMessage = "Image data required.",
                    AgentType = AgentTypeConsts.VisionMask
                };

            // CRITICAL: Parse intent from prompt, not hardcoded!
            var detectionIntent = _promptAnalyzer.AnalyzePrompt(dataset.SystemPrompt);
            Logger.Info($"[VisionMask] Detection: {_promptAnalyzer.SummarizeIntent(detectionIntent)}");

            if (images.Count == 1)
            {
                var image = images[0];
                var imageBytes = Convert.FromBase64String(image.ImageBase64);
                return await ExecuteAnalysisAsync(
                    dataset,
                    imageBytes,
                    image.FileName ?? "image",
                    userPrompt,
                    detectionIntent);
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
                    detectionIntent);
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
    /// Execute analysis - metadata-driven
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
            // Validate
            if (imageData == null || imageData.Length == 0)
                throw new UserFriendlyException("Image data is empty.");

            var mediaType = DetectImageMediaType(fileName, imageData);
            if (string.IsNullOrEmpty(mediaType))
                throw new UserFriendlyException($"Unsupported format: {fileName}");

            // Upload
            var imageUrl = await UploadImageToBlobStorageAsync(imageData, fileName);

            // Analyze
            var visionData = await GetVisionAnalysisAsync(imageUrl);

            // Process with detection intent (NOT hardcoded!)
            var processed = ProcessVisionData(visionData, detectionIntent, fileName);

            return new VisionMaskResponseDto
            {
                Success = true,
                UserPrompt = userPrompt,
                AgentType = AgentTypeConsts.VisionMask,
                ImageUrl = imageUrl,
                DetectedFeatures = processed.Features,
                AnalysisMetadata = processed.Metadata,
                ProcessingTimeMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds,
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
    /// Process vision data using detection intent
    /// COMPLETELY GENERIC - works for ANY object type
    /// </summary>
    private ProcessedVisionResult ProcessVisionData(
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
                RequestedVisualFeatures = new List<string> { "Objects", "Tags", "Description" },
                DetectionMethod = "semantic_tags_and_description",
                DetectionIntent = new DetectionIntentDto
                {
                    PrimaryTarget = detectionIntent.PrimaryTarget,
                    Keywords = detectionIntent.Keywords,
                    Characteristics = detectionIntent.Characteristics,
                    Source = "dataset_prompt"
                }
            }
        };

        // Filter tags using intent keywords (NOT hardcoded!)
        var matchingTags = new List<string>();
        var contextualTags = new List<string>();

        if (visionData.Tags != null && detectionIntent.Keywords.Any())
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

        // Convert objects to generic features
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
                        MatchType = "keyword_match",
                        Properties = new Dictionary<string, object>()
                    });
                }
            }
        }

        // Generate summary
        var featureCounts = result.Features
            .GroupBy(f => f.Label)
            .ToDictionary(g => g.Key, g => g.Count());
        result.Metadata.FeatureCountsByType = featureCounts;
        result.Metadata.AnalysisConfidence = result.Features.Any() 
            ? result.Features.Average(f => f.Confidence) 
            : 0f;
        result.Metadata.ImageDescription = visionData.Description;
        result.Metadata.Summary = GenerateSummary(detectionIntent.PrimaryTarget, result);

        Logger.Info($"[VisionMask] Found {result.Features.Count} features matching '{detectionIntent.PrimaryTarget}'");
        Logger.Info($"[VisionMask] Matching tags: {string.Join(", ", matchingTags)}");

        return result;
    }

    private string GenerateSummary(string primaryTarget, ProcessedVisionResult result)
    {
        if (result.Features.Count == 0)
            return $"No {primaryTarget} detected.";

        var counts = result.Metadata.FeatureCountsByType;
        var countStr = string.Join(", ", counts.Select(kvp => $"{kvp.Value} {kvp.Key}"));
        return $"Found {countStr}.";
    }

    // ... rest of methods remain the same (image upload, Azure API call, etc.)
}

public class ProcessedVisionResult
{
    public List<DetectedFeatureDto> Features { get; set; }
    public AnalysisMetadataDto Metadata { get; set; }
}
```

## Step 4: Register PromptAnalyzer in DI

**File:** `src/vectorapp.Application/vectorappApplicationModule.cs`

Add to `PreInitialize()`:

```csharp
public override void PreInitialize()
{
    Configuration.Modules.AbpAspNetCore()
        .CreateControllersForAppServices(
            typeof(vectorappApplicationModule).Assembly,
            typeof(vectorappWebCoreModule).Assembly
        );

    // ADD THIS
    IocManager.Register<PromptAnalyzer>(DependencyLifeStyle.Transient);
}
```

## Step 5: Test with Multiple Prompts

Create different datasets with different prompts - same code handles all:

```sql
-- Window Detection
INSERT INTO Datasets (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES (NEWID(), 'Window Analyzer', 'VisionMask', 'Analyze for WINDOWS. Look for: window, glass, pane, sash, casement, frame', 'claude-opus-4-20250514', 1, GETUTCDATE(), 0);

-- Door Detection
INSERT INTO Datasets (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES (NEWID(), 'Door Detector', 'VisionMask', 'Analyze for DOORS. Look for: door, entrance, gate, threshold, frame', 'claude-opus-4-20250514', 1, GETUTCDATE(), 0);

-- Tree Detection
INSERT INTO Datasets (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES (NEWID(), 'Tree Identifier', 'VisionMask', 'Analyze for TREES. Look for: tree, foliage, trunk, canopy, branch', 'claude-opus-4-20250514', 1, GETUTCDATE(), 0);
```

Call same endpoint with different dataset IDs - results change based on prompt!

## Benefits

| Aspect | Before | After |
|--------|--------|-------|
| **Hardcoded values** | Yes ("window", "glass") | No - all from prompt |
| **New detection type** | Modify code | Create dataset |
| **Response type** | Windows-specific DTO | Generic DTO |
| **Extensibility** | Limited | Infinite |
| **User-friendly** | Developers only | Anyone can create dataset |

---

**Result: True metadata-driven, no hardcoding, infinite flexibility!** ?
