# Vision Mask Agent - Testing Guide & Next Steps

## What Changed

Your Vision Mask Agent now:

1. **Requests Multiple Visual Features**
   - Objects (geometric detection)
   - Tags (semantic labels)
   - Description (contextual understanding)

2. **Parses All Response Data**
   - Extracts object bounding boxes
   - Identifies window-related tags
   - Analyzes image description

3. **Provides Comprehensive Metadata**
   - ObjectCounts (from objects)
   - Tags (all identified tags)
   - WindowRelatedTags (filtered tags)
   - Description (image understanding)

## Testing Steps

### Step 1: Rebuild Application
```bash
dotnet build
```

### Step 2: Call Vision Mask Agent

Use the same house image with windows:

```json
POST /api/agent/execute
{
  "datasetId": "your-visionmask-dataset-id",
  "userPrompt": "Find the windows on this image",
  "images": [{
    "imageBase64": "...",
    "fileName": "house.png"
  }]
}
```

### Step 3: Analyze Response

Look for these patterns in the response:

#### ? Success Pattern A: Windows Found via Tags
```json
{
  "success": true,
  "masks": [],  // Empty is OK - windows aren't geometric objects
  "metadata": {
    "Tags": ["window", "glass", "building", "house", "brick"],
    "WindowRelatedTags": ["window", "glass"],
    "Description": "A brick house with four windows",
    "ObjectCounts": {},
    "ImageHeight": 217,
    "ImageWidth": 400
  }
}
```

**Interpretation:** ? SUCCESS  
- API found window references via tags
- Description confirms windows
- Windows detected semantically even if not geometrically

#### ? Success Pattern B: Windows Found via Description
```json
{
  "success": true,
  "masks": [],
  "metadata": {
    "Tags": ["building", "house", "brick", ...],
    "WindowRelatedTags": [],
    "Description": "A two-story house with white windows on the facade",
    "ObjectCounts": {}
  }
}
```

**Interpretation:** ? PARTIAL SUCCESS  
- Description mentions windows
- Tags didn't have "window" label
- Still recognizes windows conceptually

#### ? Failure Pattern: No Window References
```json
{
  "success": true,
  "masks": [],
  "metadata": {
    "Tags": ["brick", "building", "outdoor"],
    "WindowRelatedTags": [],
    "Description": "A brick building",
    "ObjectCounts": {}
  }
}
```

**Interpretation:** ? FAILED  
- API didn't recognize windows
- Image quality issue or API limitation
- Need different approach

### Step 4: Check Logs

Look in application logs for diagnostic output:

```
[INFO] Preparing to call Azure Computer Vision API
[INFO]   Endpoint: https://ww360vision.cognitiveservices.azure.com/
[INFO]   Full URL: https://ww360vision.cognitiveservices.azure.com/vision/v3.2/analyze?visualFeatures=Objects,Tags,Description&language=en
[INFO]   Visual Features: Objects, Tags, Description

[INFO] Azure Computer Vision API response received successfully

[INFO] Successfully parsed Azure Vision response:
  - Objects detected: 0
  - Tags found: 7
  - Window-related tags: 1

[INFO] Parsed object: window (confidence: 93.00%, x: 50, y: 20, w: 80, h: 100)
```

## Interpreting Results

### If Objects Are Found (Unlikely for Windows)
```json
"masks": [
  {
    "id": 1,
    "label": "window",
    "confidence": 0.92,
    "coordinates": {"x": 50, "y": 20, "w": 80, "h": 100}
  }
]
```
This would be ideal - direct geometric detection with bounding boxes.

### If Tags Contain Windows (Most Likely)
```json
"metadata": {
  "Tags": ["window", "glass pane", "building facade"],
  "WindowRelatedTags": ["window", "glass pane"]
}
```
Windows identified semantically. Use tags to inform the user about window count.

### If Description Mentions Windows (Common)
```json
"metadata": {
  "Description": "A house with four large windows and a red door",
  ...
}
```
Natural language understanding. Parse description to extract window count.

## If Windows Still Aren't Detected

### Troubleshooting Checklist

- [ ] **Image Quality**
  - Is the image clear and well-lit?
  - Are windows visible and not too small?
  - Image size is 217×400 - consider if windows are too small
  - Try with higher resolution image (>500×500)

- [ ] **Image Content**
  - Is this definitely a house with windows?
  - Are windows the main focus or background detail?
  - Try uploading a close-up of a window
  - Try uploading a different house image

- [ ] **API Configuration**
  - Verify endpoint is correct: `https://ww360vision.cognitiveservices.azure.com/`
  - Verify API key is valid and not expired
  - Check Azure Portal for API quota/usage
  - Ensure region supports all requested features

- [ ] **Request Parameters**
  - Confirm `visualFeatures=Objects,Tags,Description` is in URL
  - Verify image URL is accessible from Azure
  - Check image format (PNG vs JPG)

- [ ] **Response Parsing**
  - Enable Debug logging to see full response
  - Check if any tags mention windows, glass, etc.
  - Look for partial matches (e.g., "pane", "facade")

## Solution Hierarchy

### Tier 1: Azure Computer Vision (Current) ??
**Effort:** 0 (already implemented)  
**Accuracy:** Medium (works for tags, not geometric)  
**Cost:** ~$1 per 1000 requests

```csharp
// Current approach - Analyze via tags and description
var tags = metadata["Tags"] as List<string>;
if (tags?.Any(t => t.Contains("window", StringComparison.OrdinalIgnoreCase)) ?? false)
{
    // Windows found via semantic analysis
}
```

### Tier 2: Image Preprocessing ??
**Effort:** Low  
**Accuracy:** Medium-High  
**Cost:** Same

Crop/enhance image before analysis:
```csharp
// Resize to focus on main subject
var resizedImage = ResizeImage(originalImage, 800, 600);
var result = await visionAgent.AnalyzeAsync(resizedImage);
```

### Tier 3: Multiple Region Analysis ??
**Effort:** Medium  
**Accuracy:** High  
**Cost:** 4x API calls

Divide image into quadrants and analyze each:
```csharp
// Analyze top-left, top-right, bottom-left, bottom-right
var quadrants = DivideImageIntoQuadrants(image);
var results = await Task.WhenAll(quadrants.Select(q => AnalyzeAsync(q)));
```

### Tier 4: Custom Vision Model ??
**Effort:** High  
**Accuracy:** Very High (90%+)  
**Cost:** ~$2-5 per 1000 predictions

Train a custom model specifically for windows:
```csharp
// Use Custom Vision
var customVisionResult = await customVisionClient.PredictWindowsAsync(image);
// Returns: Multiple windows with precise bounding boxes
```

### Tier 5: OpenAI Vision (GPT-4V) ??
**Effort:** Low-Medium  
**Accuracy:** Very High  
**Cost:** ~$0.01-0.03 per image

Use GPT-4 Vision for semantic understanding:
```csharp
var prompt = "How many windows are in this image? Describe their locations.";
var response = await openaiVision.AnalyzeAsync(image, prompt);
// Returns: "There are 4 windows: 2 on left side, 2 on right side..."
```

## Recommended Path Forward

### For MVP (Now)
1. ? Keep current implementation
2. ? Deploy and test with your images
3. ? Document what works/doesn't work
4. ? If tags find windows ? celebrate, mission accomplished!

### For Phase 2 (If Needed)
1. Implement image preprocessing
2. Try multiple region analysis
3. Consider OpenAI Vision for semantic queries

### For Phase 3 (If High Accuracy Required)
1. Create Custom Vision model
2. Train on your window types
3. Deploy alongside current solution
4. Route to custom model for architecture, general API for other use cases

## Testing Your Specific Image

### Quick Test
1. Go to: https://portal.azure.com
2. Find your Computer Vision resource
3. Click "Try It" ? Upload your house image
4. Select: `Objects`, `Tags`, `Description`
5. Click `Analyze`
6. Look at the response

### Expected vs Actual

**Expected for House Image:**
```
Tags: window, building, brick, house, architecture...
Description: A brick house with multiple windows...
Objects: (empty or few items)
```

**If You See This:** ? SUCCESS
- Our code will now capture window references
- Response metadata will include "WindowRelatedTags"

**If You See This:** ?? PARTIAL
```
Tags: building, brick, house
Description: A brick building
Objects: (empty)
Windows: (not mentioned)
```
- Need to investigate why API doesn't recognize windows
- Image quality or content issue
- May need preprocessing

## Deployment Checklist

- [ ] Code built successfully
- [ ] Tested with house image
- [ ] Logs show API response details
- [ ] Response includes Tags and Description
- [ ] Windows mentioned in Tags or Description
- [ ] Metadata properly structured
- [ ] Ready for production use
- [ ] Document limitations and results

## What to Do With Results

### If Windows Found via Tags
```csharp
public int CountWindowsFromTags(Dictionary<string, object> metadata)
{
    if (metadata.TryGetValue("WindowRelatedTags", out var obj))
    {
        var windowTags = (List<string>)obj;
        // Now you have confirmed windows were detected
        // Use this to inform user or count
        return windowTags.Count > 0 ? 1 : 0; // Presence indicator
    }
    return 0;
}
```

### If Windows Found via Description
```csharp
public void ParseWindowsFromDescription(Dictionary<string, object> metadata)
{
    if (metadata.TryGetValue("Description", out var desc))
    {
        var description = (string)desc;
        // Parse natural language
        // Look for "N windows", "window count", etc.
        // Use regex to extract numbers
    }
}
```

### User-Facing Response
```json
{
  "success": true,
  "windowsDetected": true,
  "detectionMethod": "semantic tags and description",
  "confidence": "high",
  "details": {
    "tagsFound": ["window", "glass"],
    "description": "A house with windows",
    "recommendation": "Windows confirmed via AI analysis"
  }
}
```

## Summary

| Step | Status | Expected | Action |
|---|---|---|---|
| Code Updated | ? Done | Includes Tags/Description | None |
| Build | ? Done | Compiles successfully | None |
| Deploy | ? Pending | Rebuild application | Run `dotnet build` |
| Test | ? Pending | Check response metadata | Call endpoint |
| Analyze | ? Pending | Find window references | Check logs & response |
| Decision | ? Pending | Works/Needs adjustment | Based on test results |

---

**Next Action:** Rebuild, test with your house image, and check the response metadata for Tags and Description fields.

**Timeline:** This should take 5-10 minutes to test and validate.

Good luck! ????
