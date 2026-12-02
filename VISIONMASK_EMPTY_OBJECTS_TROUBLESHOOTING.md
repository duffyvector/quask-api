# Vision Mask Agent - Empty Objects Detection Troubleshooting

## Problem
Vision Mask Agent returned empty `masks` array even though the image contains 4 windows of a house.

## Changes Applied

### 1. Enhanced API Request
**Before:**
```
/vision/v3.2/analyze?visualFeatures=Objects
```

**After:**
```
/vision/v3.2/analyze?visualFeatures=Objects,Tags,Description&language=en
```

**Why:** Multiple visual features increase detection coverage. Even if `Objects` returns empty, `Tags` and `Description` may contain window references.

### 2. Improved Response Parsing
Now extracts and analyzes:
- ? **Objects** - Direct object detection (bounding boxes)
- ? **Tags** - Descriptive tags (including window-related)
- ? **Description** - Image description (may mention windows)

### 3. Window-Specific Detection
Added filters to identify window-related content:
- Tags containing "window", "glass", or "pane"
- Description text containing "window"
- Confidence scores for each detection

## What to Check Next

### Step 1: Look at the Logs
After calling the agent, check the application logs for:

```
[INFO] Parsed Azure Vision response:
  - Objects detected: 0 or more
  - Tags found: X
  - Window-related tags: X
```

### Step 2: Check the Response Metadata
The response now includes:
```json
"metadata": {
  "Tags": ["..."],
  "WindowRelatedTags": ["window", "..."],
  "Description": "A house with windows...",
  "ObjectCounts": {},
  "ImageHeight": 217,
  "ImageWidth": 400
}
```

### Step 3: Diagnostic Steps

#### Scenario A: Tags contain window references
```
? SUCCESS: API found windows via tags
   ? Look at "WindowRelatedTags" in metadata
   ? API recognized windows but couldn't get precise bounding boxes
   ? Consider using tags for window identification
```

#### Scenario B: Description mentions windows
```
? PARTIAL: API mentions windows in description
   ? Check "Description" field in metadata
   ? API recognized windows conceptually
   ? Try different visual features
```

#### Scenario C: No tags or description mentions windows
```
? ISSUE: API not recognizing windows
   ? Image quality may be too low (217×400 is small)
   ? Windows may be distant in the image
   ? API confidence threshold filtering them out
   ? Consider resizing/enhancing image
```

## Why Objects Array Is Empty

### Common Causes:

1. **Image Resolution Too Low**
   - Your image: 217×400 pixels
   - Windows very small relative to image size
   - Azure API needs clearer object definition
   - **Fix:** Crop or resize to focus on windows

2. **Windows Are Not in "Objects" Category**
   - Azure Computer Vision's "Objects" feature detects distinct objects
   - Windows in buildings are architectural features, not discrete objects
   - **Solution:** Use Tags or Description instead
   - **Fix:** API now returns tags like "window", "glass"

3. **API Confidence Filtering**
   - Low-confidence detections filtered out
   - Small or distant windows may have low confidence
   - **Fix:** Review tags for partial matches

## Recommended Solutions

### Option 1: Use Tags for Window Detection (Recommended)
Instead of relying on bounding boxes, identify windows via tags:
```csharp
// In response metadata:
// "WindowRelatedTags": ["window", "glass pane", ...]
```

### Option 2: Enhance Image Before Analysis
Preprocess the image:
- Crop to focus on specific areas
- Increase resolution if possible
- Improve contrast/clarity
- Upload each area separately

### Option 3: Use Different API
Consider alternatives:
- **Azure Form Recognizer** - For structured layouts
- **Custom Vision** - Train model for windows
- **Azure Video Analyzer** - For analyzing building features

## Testing the Fix

1. **Rebuild Application**
   ```bash
   dotnet build
   ```

2. **Call Vision Mask Agent Again**
   ```json
   {
     "datasetId": "your-dataset-id",
     "userPrompt": "Find the windows on this image",
     "images": [{ "imageBase64": "...", "fileName": "house.png" }]
   }
   ```

3. **Check Response**
   ```json
   {
     "success": true,
     "masks": [],  // May still be empty if API doesn't detect objects
     "metadata": {
       "Tags": ["window", "building", "house", ...],
       "WindowRelatedTags": ["window", ...],
       "Description": "A two-story house with windows...",
       "ImageHeight": 217,
       "ImageWidth": 400
     }
   }
   ```

4. **Evaluate Results**
   - ? `Tags` or `WindowRelatedTags` found? ? API recognizes windows
   - ? `Description` mentions windows? ? API understands image content
   - ? Nothing mentions windows? ? Image quality or object type issue

## Implementation Details

### New Metadata Fields
```json
"metadata": {
  "ObjectCounts": {},           // From objects array
  "Tags": [],                   // All identified tags
  "WindowRelatedTags": [],      // Filtered window-related tags
  "Description": "",            // Image description
  "ImageHeight": 217,           // Image dimensions
  "ImageWidth": 400
}
```

### Logging Output
When processing an image, look for logs like:
```
[INFO] Preparing to call Azure Computer Vision API
[INFO]   Visual Features: Objects, Tags, Description
[INFO] Parsed 4 tags (1 window-related)
[INFO] Found window-related tag: window
[INFO] Image description: A house with windows...
```

## Next Steps if Still Not Working

1. **Check API Limits**
   - Verify API key is valid
   - Check usage quotas
   - Ensure region has required features

2. **Try Crop-Based Detection**
   ```csharp
   // Crop image to window areas and analyze separately
   // This often improves detection accuracy
   ```

3. **Verify Image Format**
   - Ensure PNG/JPG is valid
   - Check image isn't corrupted
   - Verify dimensions (217×400 is small)

4. **Consider Azure Form Recognizer**
   - Better for architectural/structured layouts
   - Can detect windows as structural elements
   - More expensive but more accurate for buildings

## Summary

| What Changed | Why | Expected Result |
|---|---|---|
| Added Tags & Description | Multiple features increase detection coverage | May find windows via tags if not objects |
| Parse tags | Extract semantic information | "WindowRelatedTags" shows window references |
| Filter for "window" keywords | Focus on relevant results | Identify window-specific tags |
| Enhanced logging | Diagnostic visibility | See exactly what API returned |

**Next Action:** Rebuild and test. Check logs for Tags/Description window references. If found, windows are being detected semantically even if not geometrically.

---

**Status:** ? Code Updated  
**Testing:** Required  
**Expected Outcome:** Tags or Description should mention windows
