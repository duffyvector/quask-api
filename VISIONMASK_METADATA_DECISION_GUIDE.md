# Vision Mask Agent - Metadata-Driven Refactor Decision Guide

## Your Requirement
> "I do not want to hard code any object detection. This should all be metadata driven by the dataset agent's prompt and the result DTOs should be abstract."

## What This Means

### ? NOT This (Current)
```csharp
// Hardcoded for windows
if (tags.Contains("window") || tags.Contains("glass") || tags.Contains("pane"))
{
    // Only works for windows!
}
```

### ? YES This (Desired)
```csharp
// Read detection keywords from Dataset.SystemPrompt
var detectionIntent = _promptAnalyzer.AnalyzePrompt(dataset.SystemPrompt);
var keywords = detectionIntent.Keywords;  // ["window", "glass", "pane"]

if (tags.Any(tag => keywords.Any(k => tag.Contains(k))))
{
    // Works for ANY object type defined in prompt!
}
```

## Architecture at a Glance

```
Dataset (User Creates)
?? Name: "Window Detective"
?? SystemPrompt: "Analyze for WINDOWS. Look for: window, glass, pane..."
?? AgentType: "VisionMask"
    ?
PromptAnalyzer (Code Extracts Intent)
?? Parses: "Analyze for WINDOWS. Look for: window, glass, pane..."
?? Returns: DetectionIntent
    ?? PrimaryTarget: "windows"
    ?? Keywords: ["window", "glass", "pane", ...]
    ?? Characteristics: []
    ?
VisionMaskAgentExecutor (Uses Intent, Not Hardcoding)
?? Call Azure Vision API
?? Filter tags using detectionIntent.Keywords
?? Create DetectedFeatureDto (generic, not window-specific)
?? Return response with rich metadata
    ?
Client (Knows What Was Detected)
?? "detectionIntent.primaryTarget": "windows"
?? "detectedFeatures": [...]  ? Not window-specific!
?? "analysisMetadata": {...}
?? Complete story of analysis
```

## Files to Create/Modify

| # | File | Type | What |
|---|------|------|------|
| 1 | `Agents/PromptAnalyzer.cs` | NEW | Parses dataset prompt to extract detection intent |
| 2 | `Configuration/Dtos/AgentResponseDto.cs` | MODIFY | Add generic DTOs (DetectedFeatureDto, AnalysisMetadataDto) |
| 3 | `Agents/VisionMaskAgentExecutor.cs` | MODIFY | Use PromptAnalyzer, remove hardcoded "window" logic |
| 4 | `vectorappApplicationModule.cs` | MODIFY | Register PromptAnalyzer in DI |

## PromptAnalyzer: The Key Component

This service does ONE thing: **Parse Dataset.SystemPrompt to extract detection intent**

```csharp
// Input
var prompt = "Analyze for WINDOWS. Look for: window, glass, pane, sash";

// Process
var analyzer = new PromptAnalyzer();
var intent = analyzer.AnalyzePrompt(prompt);

// Output
intent.PrimaryTarget  // "windows"
intent.Keywords       // ["window", "glass", "pane", "sash"]
```

**Supports Multiple Formats:**
- "Analyze for WINDOWS. Look for: window, glass, pane"
- "Find DOORS in this image. Keywords: door, entrance, gate"
- "Detect TREES. Characteristics: foliage, trunk, green"

**All get parsed correctly** ? Keywords extracted ? Used for filtering

## Generic Response DTOs

### BEFORE: Windows-Specific
```csharp
public class VisionMaskResponseDto
{
    public List<MaskObject> Masks { get; set; }  ? Windows-specific name
    public int WindowCount { get; set; }          ? Windows-specific
}

public class MaskObject
{
    public string Label { get; set; }  // "window"
}
```

### AFTER: Abstract & Generic
```csharp
public class VisionMaskResponseDto
{
    public List<DetectedFeatureDto> DetectedFeatures { get; set; }  ? Generic
    public AnalysisMetadataDto AnalysisMetadata { get; set; }       ? Rich data
}

public class DetectedFeatureDto
{
    public string Label { get; set; }  // Could be "window", "door", "tree"
    public float Confidence { get; set; }
    public string MatchType { get; set; }  // How it matched
    public Dictionary<string, object> Properties { get; set; }  // Flexible
}

public class AnalysisMetadataDto
{
    public DetectionIntentDto DetectionIntent { get; set; }  // What we looked for
    public List<string> MatchingTags { get; set; }           // What was found
    public Dictionary<string, int> FeatureCountsByType { get; set; }
    public string Summary { get; set; }
}
```

**Benefits:**
- ? No hardcoded assumptions
- ? Works for any object type
- ? Complete transparency
- ? Easy to extend

## Processing Pipeline

```
1. User calls with Dataset + Image
   ?
2. Load Dataset.SystemPrompt
   ?
3. PromptAnalyzer.AnalyzePrompt(prompt)
   ? Returns: DetectionIntent with keywords
   ?
4. Call Azure Vision API
   ? Returns: Tags, Description, Objects
   ?
5. ProcessVisionResults(visionData, detectionIntent)
   ? Filter tags using detectionIntent.Keywords (NOT hardcoded!)
   ? Create DetectedFeatureDto objects (generic)
   ? Populate AnalysisMetadataDto (rich metadata)
   ?
6. Return VisionMaskResponseDto
   ? Complete and transparent
```

## Use Case Examples

### Use Case 1: Window Detective
```sql
Dataset: Window Detective
Prompt: "Analyze for WINDOWS. Look for: window, glass, pane, sash, casement"
```
User uploads house image ? Returns window detection

### Use Case 2: Door Detector
```sql
Dataset: Door Detector
Prompt: "Analyze for DOORS. Look for: door, entrance, gate, threshold"
```
Same user, same code, SAME IMAGE ? Returns door detection

### Use Case 3: Furniture Finder
```sql
Dataset: Furniture Finder
Prompt: "Analyze for FURNITURE. Look for: chair, table, sofa, bed, desk"
```
Same user, same code, SAME IMAGE ? Returns furniture detection

**ZERO code changes between use cases!** ?

## Response Comparison

### BEFORE (Hardcoded for Windows)
```json
{
  "masks": [],
  "metadata": {
    "WindowRelatedTags": ["window", "sash window"],
    "Description": "a house..."
  }
}
```

### AFTER (Generic for Any Type)
```json
{
  "detectedFeatures": [
    {
      "label": "window",
      "confidence": 0.93,
      "matchType": "keyword_match"
    }
  ],
  "analysisMetadata": {
    "detectionIntent": {
      "primaryTarget": "windows",
      "keywords": ["window", "glass", "pane"]
    },
    "matchingTags": ["window", "sash window"],
    "summary": "Found 1 window."
  }
}
```

## Decision Points

### Q: Should detection keywords be in Code or Dataset Prompt?
**A:** Dataset Prompt (via PromptAnalyzer)
- ? Users control via dataset configuration
- ? No code changes for new detection types
- ? Non-developers can create datasets
- ? Changes without redeployment

### Q: Should response DTOs be Windows-Specific?
**A:** No, make them Generic
- ? "DetectedFeatureDto" not "MaskObject"
- ? Works for windows, doors, trees, vehicles
- ? Reusable for all detection types
- ? Clients don't care what's being detected

### Q: Should we hardcode tag filters?
**A:** No, derive from Prompt
- ? PromptAnalyzer reads prompt
- ? Extracts keywords at runtime
- ? Uses those keywords for filtering
- ? No hardcoded ["window", "glass", "pane"]

### Q: What about multi-feature detection (windows + doors)?
**A:** Single dataset with combined keywords
```
Prompt: "Analyze for ARCHITECTURE. Look for: window, glass, door, entrance, roof"
```
Same code returns all matches.

## Implementation Roadmap

**Phase 1: Foundation** (Easy)
- ? Create PromptAnalyzer service
- ? Refactor Response DTOs
- ? Register in DI

**Phase 2: Integration** (Medium)
- ? Update VisionMaskAgentExecutor
- ? Remove hardcoded tags
- ? Use prompt-based keywords

**Phase 3: Validation** (Easy)
- ? Test with multiple datasets
- ? Verify generic responses
- ? Document for users

**Phase 4: Deployment** (Easy)
- ? Build and deploy
- ? Create test datasets
- ? Monitor usage

## Testing Your Implementation

### Test 1: Parse Different Prompts
```csharp
var analyzer = new PromptAnalyzer();

var windowPrompt = "Analyze for WINDOWS. Look for: window, glass";
var windowIntent = analyzer.AnalyzePrompt(windowPrompt);
Assert.Equal("windows", windowIntent.PrimaryTarget);
Assert.Contains("window", windowIntent.Keywords);

var doorPrompt = "Analyze for DOORS. Look for: door, gate";
var doorIntent = analyzer.AnalyzePrompt(doorPrompt);
Assert.Equal("doors", doorIntent.PrimaryTarget);
Assert.Contains("door", doorIntent.Keywords);
```

### Test 2: Generic Response Processing
```csharp
// Different datasets, same code
var windowDataset = /* ... */;
var doorDataset = /* ... */;

// Call with window dataset
var windowResult = await executor.ExecuteAsync(windowDataset, userPrompt, null, images);
Assert.Equal("windows", windowResult.AnalysisMetadata.DetectionIntent.PrimaryTarget);

// Call with door dataset (same code!)
var doorResult = await executor.ExecuteAsync(doorDataset, userPrompt, null, images);
Assert.Equal("doors", doorResult.AnalysisMetadata.DetectionIntent.PrimaryTarget);
```

## Success Checklist

- [ ] PromptAnalyzer created and works
- [ ] PromptAnalyzer parses multiple prompt formats
- [ ] VisionMaskAgentExecutor uses PromptAnalyzer
- [ ] VisionMaskAgentExecutor has NO hardcoded tags
- [ ] Response DTOs are generic (DetectedFeatureDto, not MaskObject)
- [ ] AnalysisMetadataDto includes DetectionIntent
- [ ] Tests pass with different datasets
- [ ] Documentation updated with prompt syntax
- [ ] All code references reviewed for hardcoding
- [ ] Ready for production deployment

## Expected Outcome

### Before Refactor
- Windows detection only
- Code tightly coupled to use case
- Adding new detection type = Development + Deployment

### After Refactor
- Windows, doors, trees, vehicles, furniture detection
- Code completely generic
- Adding new detection type = Create dataset (users can do this!)
- Zero code changes for new detection types
- **Truly metadata-driven architecture!** ?

---

**Your requirement is fully addressed by this architecture.** Ready to implement? ??
