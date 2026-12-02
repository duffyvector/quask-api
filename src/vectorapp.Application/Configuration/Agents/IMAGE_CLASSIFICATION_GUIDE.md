# Image Classification & Routing Use Case Guide

## Overview

This implementation enables **Vision AI to analyze uploaded images and route to specific support paths** based on AI-detected issue types.

**Use Case Example: Window Problem Support**
```
User uploads window photo
    ?
Vision AI analyzes image
    ?
AI detects: "cracked_window" (92% confidence)
    ?
Route to nested path: "cracked_window_path"
    ?
Provide targeted RAG response: "How to repair cracked windows"
```

---

## Architecture

### Three-Layer System

```
????????????????????????????????????????
? Layer 1: GuidedFlow Topics           ? ? Fast FAQ answers
? (Simple Q&A, no image needed)        ?
????????????????????????????????????????
         ? (no match)
????????????????????????????????????????
? Layer 2: Declarative Logic           ? ? Smart routing
? (Conditions + Actions + Nesting)     ?
?                                      ?
? Actions:                             ?
? - rag                                ?
? - appointment                        ?
? - image_classify ? NEW!              ?
? - fieldcollection                    ?
????????????????????????????????????????
         ? (no match)
????????????????????????????????????????
? Layer 3: Fallback RAG                ? ? Generic knowledge
? (Vector search + AI response)        ?
????????????????????????????????????????
```

### Image Classification Flow

```
User uploads image
    ?
WebChatAgentExecutorV2 triggers image_classify action
    ?
ImageClassificationService.ClassifyImageAsync()
    ?
Claude Vision API analyzes image + classification prompt
    ?
Parse AI response ? ImageClassificationResultDto
    ?
Check confidence threshold
    ?
Store in variables (classificationResult)
    ?
Evaluate nested paths based on classificationId
    ?
Execute appropriate nested path action
```

---

## Files Created

| File | Purpose |
|------|---------|
| `ImageClassificationResultDto.cs` | Result DTO + classification constants |
| `ImageClassifyActionConfigDto.cs` | Action configuration |
| `ImageClassificationService.cs` | Vision AI integration |
| `WINDOW_ISSUE_CLASSIFICATION_EXAMPLE.json` | Example JSON logic config |
| Updated `WebChatLogicEngine.cs` | Added image_classify action handler |

---

## Step-by-Step Implementation

### 1. **User Uploads Image**

**Razor Page Component:**
```html
<form asp-page-handler="SendWithImage" method="post" enctype="multipart/form-data">
    <input type="file" name="image" accept="image/*" />
    <input type="hidden" name="datasetId" value="@Model.DatasetId" />
    <textarea name="userPrompt" placeholder="Describe your issue..."></textarea>
    <button type="submit">Upload & Get Help</button>
</form>
```

### 2. **Configure Declarative Logic**

In your Dataset's `AgentLogic` field, use JSON like:

```json
{
  "paths": [
    {
      "id": "window_image_analysis",
      "name": "Window Issue Analysis",
      "conditions": [
        {
          "type": "hasProperty",
          "target": "images",
          "value": "count"
        }
      ],
      "actions": [
        {
          "type": "image_classify",
          "config": {
            "classificationDomain": "window_issues",
            "expectedClassifications": [
              "cracked_window",
              "water_leak",
              "seal_failure",
              "wont_slide",
              "draft",
              "fogged_glass",
              "broken_hardware",
              "frame_damage"
            ],
            "minimumConfidenceThreshold": 0.70,
            "analysisPrompt": "Analyze this window image. Identify if it's cracked, leaking, has seal failure, won't slide, etc."
          },
          "outputVar": "classificationResult"
        }
      ],
      "nestedPaths": [
        {
          "id": "cracked_window_path",
          "name": "Cracked Window Fix",
          "conditions": [
            {
              "type": "equals",
              "target": "classificationResult.classificationId",
              "value": "cracked_window"
            }
          ],
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "cracked window repair safety hazard replacement",
                "topK": 5,
                "promptTemplate": "The customer has a cracked window. Provide repair guidance..."
              }
            }
          ]
        },
        {
          "id": "water_leak_path",
          "name": "Water Leak Emergency",
          "conditions": [
            {
              "type": "equals",
              "target": "classificationResult.classificationId",
              "value": "water_leak"
            }
          ],
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "window water leak emergency damage prevention",
                "topK": 5,
                "promptTemplate": "URGENT: Window water leak detected. Provide immediate guidance..."
              }
            }
          ]
        }
        // ... more nested paths for each classification
      ]
    }
  ]
}
```

### 3. **AI Analyzes & Classifies**

The Vision AI:
- Receives the image + classification prompt
- Returns structured JSON with:
  - `classificationId`: "cracked_window"
  - `confidence`: 0.92
  - `description`: "Deep horizontal crack in lower pane"
  - `severity`: "High"
  - `alternatives`: []
  - `analysisMetadata`: {affected_area, estimated_severity_impact, etc.}

### 4. **Route to Nested Path**

The logic engine:
- Stores result in `classificationResult` variable
- Evaluates nested paths based on `classificationId`
- Executes matching nested path (e.g., cracked_window_path)
- That path's RAG action gets targeted context

### 5. **Return Targeted Response**

RAG returns knowledge base results specific to cracked windows:
- Safety concerns
- Can it be repaired?
- Replacement options
- Cost estimates
- When to call professional

---

## Classification Types (Window Issues)

```
cracked_window     ? Window is Cracked
water_leak         ? Water Leak (URGENT)
seal_failure       ? Seal Failure
wont_slide         ? Window Won't Slide
draft              ? Air Draft / Infiltration
fogged_glass       ? Fogged/Condensed Glass
broken_hardware    ? Broken Hardware
frame_damage       ? Frame Damage
unknown            ? Unable to Classify
```

Each classification maps to:
- **Severity**: Critical, High, Medium, Low
- **Recommended Path**: ID of the nested path to execute
- **Routing Context**: Variables passed to nested path

---

## How It Works in Code

### WebChatAgentExecutorV2 Integration

When processing image_classify action:

```csharp
// 1. Extract image from request
var imageBase64 = request.Images[0].ImageBase64;

// 2. Get classification config from action
var config = action.Config as ImageClassifyActionConfigDto;

// 3. Call classification service
var classificationResult = await _imageClassificationService.ClassifyImageAsync(
    imageBase64,
    config.ClassificationDomain,
    config.ExpectedClassifications,
    config.AnalysisPrompt,
    config.MinimumConfidenceThreshold
);

// 4. Store result in variables
context[config.OutputVar] = classificationResult;

// 5. Continue to nested path evaluation
// Logic engine evaluates nested paths using classificationResult.ClassificationId
```

### Nested Path Condition Evaluation

The condition:
```json
{
  "type": "equals",
  "target": "classificationResult.classificationId",
  "value": "cracked_window"
}
```

Becomes:
```csharp
// GetTargetValue("classificationresult.classificationid", ..., context)
// Returns: context["classificationResult"].ClassificationId
// Which is: "cracked_window"

// Evaluation:
// "cracked_window" == "cracked_window" ? TRUE ?
// Execute nested path!
```

---

## Example: Complete Window Issue Flow

### Scenario
User uploads photo of window with water leaking through corner.

### Step 1: Image Classification
```
Prompt: "Analyze this window image. Identify if it's cracked, leaking, has seal failure..."
Image: [photo of leaking window]

Claude Response:
{
  "classificationId": "water_leak",
  "classificationName": "Water Leak",
  "confidence": 0.95,
  "severity": "Critical",
  "description": "Water visibly leaking through corner seal. Likely seal failure with water intrusion risk.",
  "analysisMetadata": {
    "affected_area": "Bottom right corner where frame meets glass",
    "urgency": "Immediate",
    "diy_fixable": false
  }
}
```

### Step 2: Path Matching
```
Evaluate nested paths:
- cracked_window_path: classificationId == "cracked_window" ? FALSE
- water_leak_path: classificationId == "water_leak" ? TRUE ? EXECUTE!
- seal_failure_path: (not evaluated, water_leak matched first)
```

### Step 3: Execute Water Leak Path
```
{
  "type": "rag",
  "config": {
    "query": "window water leak emergency damage prevention moisture",
    "topK": 5,
    "promptTemplate": "URGENT: Window water leak detected. Provide: 1) Immediate damage prevention steps, 2) Root cause analysis, 3) Permanent solution, 4) Professional assessment timeline"
  }
}
```

### Step 4: RAG Response
Knowledge base returns:
- Immediate: Dry area, place towels, don't use window
- Cause: Seal failure around frame
- Temporary: Apply weatherstripping tape
- Permanent: Professional seal re-caulking or replacement
- Timeline: Can wait 24 hours for professional

---

## Alternative Classifications to Implement

### Product Defect Assessment
```
perfect_condition
minor_cosmetic_issue
functional_defect
major_damage
safety_hazard
```

### Damage Assessment (Insurance)
```
no_damage
minor_damage
moderate_damage
major_damage
total_loss
```

### Vehicle Condition Report
```
excellent
good
fair
poor
inoperable
```

---

## Error Handling

### Confidence Below Threshold
If AI confidence < 0.70:
```
classificationId: "unknown"
Routes to fallback/general path
User prompted for more details
```

### Invalid Image
If image too small/corrupted:
```
API error ? Catch in ImageClassificationService
Returns: UserFriendlyException
User sees: "Please upload a clearer image"
```

### Multiple Issues Detected
```
classificationId: Primary issue (highest confidence)
alternatives[]: Other issues detected
Example: Primary = "cracked_window", Alternatives = ["seal_failure", "frame_damage"]
```

---

## Testing Checklist

- [ ] Upload valid image (JPG, PNG)
- [ ] AI classifies correctly
- [ ] Confidence score is accurate
- [ ] Nested path matches classification
- [ ] RAG returns targeted results
- [ ] Alternative classifications stored
- [ ] Metadata populated correctly
- [ ] Error handling works (invalid image)
- [ ] Severity levels appropriate
- [ ] Routing context available in nested path

---

## Performance Considerations

| Step | Time |
|------|------|
| Image upload | <1 sec |
| Claude Vision API | 2-5 sec |
| Classification parse | <100ms |
| Nested path eval | <100ms |
| RAG search | 1-2 sec |
| Claude RAG response | 2-5 sec |
| **Total** | **6-13 sec** |

For faster responses, cache classification results by image hash.

---

## Next Steps

1. **Register IImageClassificationService in DI**
   ```csharp
   services.AddTransient<IImageClassificationService, ImageClassificationService>();
   ```

2. **Update WebChatAgentExecutorV2**
   - Add handler for image_classify actions
   - Pass classification result to nested path evaluation

3. **Create Razor Page Component**
   - Image upload input
   - Pass images to ExecuteAgentAsync

4. **Test with Sample Images**
   - Window photos (cracked, leaking, etc.)
   - Verify routing works correctly

5. **Monitor Claude Vision API Usage**
   - Cost per image analysis
   - Quality of classifications
   - Adjust confidence thresholds as needed

---

## Code Reference

### ImageClassificationResultDto Properties

```csharp
public string ClassificationId          // "cracked_window"
public string ClassificationName        // "Window is Cracked"
public float Confidence                 // 0.92
public string Severity                  // "High"
public string Description               // Detailed analysis
public List<AlternativeClassificationDto> Alternatives
public Dictionary<string, object> AnalysisMetadata
public string RecommendedPath          // Nested path ID to execute
public Dictionary<string, string> RoutingContext
```

### ImageClassifyActionConfigDto Properties

```csharp
public string ClassificationDomain           // "window_issues"
public List<string> ExpectedClassifications  // Possible values
public float MinimumConfidenceThreshold      // 0.70 default
public string AnalysisPrompt                 // Custom prompt
public string OutputVar                      // Variable name
public bool StopOnError                      // Stop if fails?
```

---

**You now have a complete system for image classification and intelligent routing!** ??
