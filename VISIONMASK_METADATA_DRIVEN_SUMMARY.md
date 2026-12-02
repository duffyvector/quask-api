# Vision Mask Agent - Metadata-Driven Refactor Summary

## Executive Summary

Transform Vision Mask Agent from **hardcoded window detection** to **completely metadata-driven object detection** where:
- ? All detection keywords come from Dataset SystemPrompt
- ? Same code detects windows, doors, trees, vehicles, people, etc.
- ? Response DTOs are abstract and generic (not window-specific)
- ? Users create datasets with different prompts to detect different objects
- ? Zero code changes needed for new detection types

## Current Hardcoded Approach ?

```csharp
// Hardcoded for windows only!
private List<string> windowTags = new[] { "window", "glass", "pane" };

if (tags?.Any(t => windowTags.Any(w => t.Contains(w))) ?? false)
{
    // Only works for windows
}
```

**Problems:**
- Only detects windows
- To detect doors, write new code
- To detect trees, write new code
- Not maintainable or scalable
- Code tied to specific use case

## Desired Metadata-Driven Approach ?

```csharp
// Read from Dataset.SystemPrompt at runtime!
var detectionIntent = _promptAnalyzer.AnalyzePrompt(dataset.SystemPrompt);

// Generic filtering based on prompt
var relevantTags = tags.Where(tag => 
    detectionIntent.Keywords.Any(keyword => 
        tag.Contains(keyword, StringComparison.OrdinalIgnoreCase)
    )
).ToList();
```

**Benefits:**
- Detects windows, doors, trees, vehicles, people, etc.
- Users create datasets with different prompts
- No code modification needed
- Completely extensible
- Response DTOs are abstract and reusable

## Key Components to Create/Modify

### 1. PromptAnalyzer Service (NEW)
**Purpose:** Parse Dataset SystemPrompt to extract detection intent

**Input:**
```
"Analyze for WINDOWS. Look for: window, glass, pane, sash, casement, dormer"
```

**Output:**
```csharp
new DetectionIntent
{
    PrimaryTarget = "windows",
    Keywords = ["window", "glass", "pane", "sash", "casement", "dormer"],
    Characteristics = []
}
```

**Usage:** Parse prompt once at start of analysis, use throughout

### 2. Response DTOs (REFACTOR)
**Before:** Windows-specific
```csharp
public class VisionMaskResponseDto
{
    public List<MaskObject> Masks { get; set; }  // ? Windows-specific name
    public Dictionary<string, object> Metadata { get; set; }
}
```

**After:** Generic and abstract
```csharp
public class VisionMaskResponseDto
{
    public List<DetectedFeatureDto> DetectedFeatures { get; set; }  // ? Generic
    public AnalysisMetadataDto AnalysisMetadata { get; set; }       // ? Rich metadata
}

public class DetectedFeatureDto
{
    public string Label { get; set; }  // Could be "window", "door", "tree"
    public float Confidence { get; set; }
    public BoundingBoxDto BoundingBox { get; set; }
    public Dictionary<string, object> Properties { get; set; }  // Feature-specific
    public string MatchType { get; set; }  // How it matched
}

public class AnalysisMetadataDto
{
    public DetectionIntentDto DetectionIntent { get; set; }  // What we looked for
    public List<string> AllDetectedTags { get; set; }       // All tags found
    public List<string> MatchingTags { get; set; }          // Tags matching intent
    public List<string> ContextualTags { get; set; }        // Supporting tags
    public Dictionary<string, int> FeatureCountsByType { get; set; }
    public string Summary { get; set; }  // Human-readable result
}
```

### 3. VisionMaskAgentExecutor (REFACTOR)
**Before:** Hardcoded window detection logic

**After:** Generic processing using detection intent
```csharp
1. Inject PromptAnalyzer
2. Parse dataset.SystemPrompt to get DetectionIntent
3. Use intent.Keywords to filter tags (not hardcoded!)
4. Return generic DetectedFeatureDto objects
5. Populate AnalysisMetadataDto with complete story
```

## Configuration Examples

### Window Detection Dataset
```sql
INSERT INTO Datasets 
    (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES 
    (NEWID(), 'Window Detective', 'VisionMask', 
     'Analyze for WINDOWS. Look for: window, glass, pane, sash, casement, dormer, frame, bay window, window frame',
     'claude-opus-4-20250514', 1, GETUTCDATE(), 0);
```

### Door Detection Dataset
```sql
INSERT INTO Datasets 
    (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES 
    (NEWID(), 'Door Detector', 'VisionMask', 
     'Analyze for DOORS. Look for: door, entrance, gate, doorway, sliding door, french door, threshold',
     'claude-opus-4-20250514', 1, GETUTCDATE(), 0);
```

### Furniture Detection Dataset
```sql
INSERT INTO Datasets 
    (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES 
    (NEWID(), 'Furniture Finder', 'VisionMask', 
     'Analyze for FURNITURE. Look for: chair, table, sofa, couch, bed, desk, cabinet, shelving, lamp',
     'claude-opus-4-20250514', 1, GETUTCDATE(), 0);
```

### Vehicle Detection Dataset
```sql
INSERT INTO Datasets 
    (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES 
    (NEWID(), 'Vehicle Tracker', 'VisionMask', 
     'Analyze for VEHICLES. Look for: car, truck, bus, motorcycle, bicycle, automobile, vehicle, SUV',
     'claude-opus-4-20250514', 1, GETUTCDATE(), 0);
```

**All use the EXACT SAME CODE!** ?

## Response Example (Abstract, Not Window-Specific)

```json
{
  "success": true,
  "userPrompt": "Find architectural features",
  "agentType": "VisionMask",
  "imageUrl": "https://...",
  
  "detectedFeatures": [
    {
      "id": 1,
      "label": "window",
      "confidence": 0.93,
      "boundingBox": null,
      "properties": {},
      "matchType": "keyword_match",
      "imageIndex": 0
    },
    {
      "id": 2,
      "label": "door",
      "confidence": 0.87,
      "boundingBox": null,
      "properties": {},
      "matchType": "keyword_match",
      "imageIndex": 0
    }
  ],
  
  "analysisMetadata": {
    "detectionIntent": {
      "primaryTarget": "architectural features",
      "keywords": ["window", "door", "gate", "entrance"],
      "characteristics": [],
      "source": "dataset_prompt"
    },
    "allDetectedTags": ["building", "window", "door", "house", "brick", "roof"],
    "matchingTags": ["window", "door"],
    "contextualTags": ["building", "house", "brick", "roof"],
    "imageDescription": "A brick house with windows and a front door",
    "featureCountsByType": {
      "window": 1,
      "door": 1
    },
    "analysisConfidence": 0.90,
    "imageHeight": 217,
    "imageWidth": 400,
    "requestedVisualFeatures": ["Objects", "Tags", "Description"],
    "detectionMethod": "semantic_tags_and_description",
    "summary": "Found 1 window and 1 door."
  },
  
  "processingTimeMs": 2280,
  "generatedAt": "2026-09-02T20:14:26Z"
}
```

## Implementation Steps

| # | Task | File | Impact |
|---|------|------|--------|
| 1 | Create PromptAnalyzer | `Agents/PromptAnalyzer.cs` | NEW |
| 2 | Add DetectionIntent class | `Agents/PromptAnalyzer.cs` | NEW |
| 3 | Refactor Response DTOs | `Configuration/Dtos/AgentResponseDto.cs` | MODIFY |
| 4 | Add DetectedFeatureDto | `Configuration/Dtos/AgentResponseDto.cs` | NEW |
| 5 | Add AnalysisMetadataDto | `Configuration/Dtos/AgentResponseDto.cs` | NEW |
| 6 | Update VisionMaskAgentExecutor | `Agents/VisionMaskAgentExecutor.cs` | MODIFY |
| 7 | Inject PromptAnalyzer | `Agents/VisionMaskAgentExecutor.cs` | MODIFY |
| 8 | Register in DI | `vectorappApplicationModule.cs` | MODIFY |
| 9 | Update ProcessVisionResults | `Agents/VisionMaskAgentExecutor.cs` | MODIFY |
| 10 | Remove hardcoded tags | `Agents/VisionMaskAgentExecutor.cs` | DELETE |

## Prompt Syntax for Users

### Supported Formats

#### Format 1: Explicit Keywords
```
"Analyze for WINDOWS. Look for: window, glass, pane, sash, casement, bay window"
```
Extracts:
- Primary target: "windows"
- Keywords: ["window", "glass", "pane", "sash", "casement", "bay window"]

#### Format 2: Characteristics
```
"Find TREES in this image. Keywords: tree, foliage, trunk, canopy. Characteristics: green, leafy, tall"
```
Extracts:
- Primary target: "trees"
- Keywords: ["tree", "foliage", "trunk", "canopy"]
- Characteristics: ["green", "leafy", "tall"]

#### Format 3: Simple
```
"Detect PEOPLE in this image"
```
Extracts:
- Primary target: "people"
- Keywords: ["person"] (inferred from primary target)

## Testing Strategy

### Test Case 1: Window Detection
```
Dataset: Window Detective
Prompt: "Analyze for WINDOWS. Look for: window, glass, pane..."
Image: House with 4 windows
Expected: DetectedFeatures includes entries with label="window"
```

### Test Case 2: Door Detection
```
Dataset: Door Detector
Prompt: "Analyze for DOORS. Look for: door, entrance, gate..."
Image: Same house image
Expected: DetectedFeatures includes entries with label="door" (if visible)
```

### Test Case 3: Mixed Detection
```
Dataset: Architectural Features
Prompt: "Analyze for ARCHITECTURE. Look for: window, door, roof, chimney..."
Image: Same house image
Expected: DetectedFeatures includes multiple types of features
```

## Before & After Comparison

### BEFORE (Hardcoded)
```
User ? Dataset (Windows Only) ? Code (Hardcoded Tags) ? MaskObject[] 
?
Limitations:
- Only works for windows
- New detection = New code
- Not extensible
```

### AFTER (Metadata-Driven)
```
User ? Dataset (Any Type) ? Parser (Read Prompt) ? Generic Code ? DetectedFeatureDto[]
?
Benefits:
- Works for anything
- New detection = New dataset
- Infinite extensibility
```

## Backward Compatibility

The refactor maintains backward compatibility:
- **Same API endpoint** - No frontend changes needed
- **Same dataset configuration** - Existing datasets still work
- **Enhanced responses** - New metadata fields added without breaking existing clients
- **Gradual migration** - Can update frontend incrementally

## Success Metrics

After implementation, validate:
- ? PromptAnalyzer correctly parses different prompt formats
- ? VisionMaskAgentExecutor uses prompt-based keywords (not hardcoded)
- ? Same code handles windows, doors, trees, vehicles
- ? Response DTOs are generic and abstract
- ? AnalysisMetadata provides complete story
- ? No "window" references in core agent code
- ? All detection intent comes from dataset.SystemPrompt
- ? Tests pass for multiple detection types

## Next Actions

1. ? **Review** this architecture document
2. ? **Create** PromptAnalyzer service
3. ? **Refactor** Response DTOs
4. ? **Update** VisionMaskAgentExecutor
5. ? **Register** PromptAnalyzer in DI
6. ? **Test** with multiple datasets
7. ? **Document** prompt syntax for users
8. ? **Deploy** to production

---

**Result: Completely metadata-driven Vision Mask Agent with zero hardcoding and infinite extensibility!** ??
