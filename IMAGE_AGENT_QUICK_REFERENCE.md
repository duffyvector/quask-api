# Image Agent - Quick Reference

## What Is It?

The **Image Agent** is an AI-powered image analysis system that:
- Analyzes single or multiple images
- Extracts information (objects, text, metadata)
- Generates descriptive tags and insights
- Suggests follow-up analysis questions
- Stores images securely in Azure Blob

---

## Quick Start

### 1. Create a Dataset
```sql
INSERT INTO Datasets (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES (
    NEWID(), 
    'Image Analyzer',
    'Image',
    'You are an expert image analyst. Provide detailed, structured analysis.',
    'claude-opus-4-20250514',
    1,
    GETUTCDATE(),
    0
)
```

### 2. Add Config (appsettings.json)
```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "sk-ant-..."
    }
  },
  "AzureBlob": {
    "ConnectionString": "DefaultEndpointsProtocol=https;...",
    "AccountName": "your-storage",
    "AccountKey": "your-key"
  }
}
```

### 3. Use It

**Single Image:**
```csharp
var result = await _imageAgent.ExecuteImageAnalysisAsync(
    datasetId: Guid.Parse("your-guid"),
    imageData: imageBytes,
    fileName: "photo.jpg",
    analysisPrompt: "Analyze this product image"
);
```

**Multiple Images:**
```csharp
var result = await _imageAgent.ExecuteMultiImageAnalysisAsync(
    datasetId: Guid.Parse("your-guid"),
    images: new List<(byte[], string)> { 
        (bytes1, "before.jpg"),
        (bytes2, "after.jpg")
    },
    analysisPrompt: "Compare these images"
);
```

---

## Response Format

```json
{
  "success": true,
  "analysisText": "Detailed analysis of the image...",
  "imageUrl": "https://storage.blob.core.windows.net/images/...",
  "imageMetadata": {
    "composition": "Wide landscape shot",
    "scene": "Mountain landscape",
    "text": null
  },
  "tags": ["mountain", "landscape", "nature"],
  "detections": [
    {
      "type": "object",
      "label": "Mountain",
      "confidence": 0.95
    }
  ],
  "suggestedFollowUps": [
    "What location is this?",
    "What time of day?",
    "Weather conditions?"
  ],
  "processingTimeMs": 2341
}
```

---

## Supported Formats

| Format | Extension |
|--------|-----------|
| JPEG | .jpg, .jpeg ? |
| PNG | .png ? |
| WebP | .webp ? |
| GIF | .gif ? |
| BMP | .bmp ? |
| TIFF | .tiff, .tif ? |

---

## Common Prompts

### Product Analysis
```
Analyze this product:
1. Type and category
2. Key features
3. Condition (1-10)
4. Recommended tags
5. Issues or defects
```

### Document/Receipt
```
Extract information:
- Vendor/Company
- Date
- Total amount
- Items
- Payment method
```

### Quality Inspection
```
Quality check:
- Identify defects
- Rate condition (1-10)
- Pass/fail assessment
- Recommended action
```

### Scene Understanding
```
Describe this scene:
- Location type
- Activity/event
- Time/season
- Key elements
- Mood/atmosphere
```

### Before/After
```
Compare these images:
1. Key differences
2. Transformation description
3. Quality rating (1-10)
4. Assessment of changes
5. Insights
```

---

## Key Classes

### ImageAgentExecutor
Main executor for image analysis
- `ExecuteImageAnalysisAsync()` - Single image
- `ExecuteMultiImageAnalysisAsync()` - Multiple images

### ImageAgentResponseDto
Response structure containing:
- `AnalysisText` - Main analysis
- `ImageUrl` - Storage URL
- `ImageMetadata` - Extracted metadata
- `Tags` - Generated tags
- `Detections` - Detected objects
- `SuggestedFollowUps` - Follow-up questions
- `ProcessingTimeMs` - Execution time

### ImageDetectionDto
Detected object structure:
- `Type` - Detection type (object, text, face)
- `Label` - What was detected
- `Confidence` - Confidence score (0-1)
- `BoundingBox` - Location in image (optional)

---

## Error Handling

```csharp
try
{
    var result = await _imageAgent.ExecuteImageAnalysisAsync(...);
    
    if (!result.Success)
    {
        Logger.Warn($"Analysis failed: {result.ErrorMessage}");
        return new { error = result.ErrorMessage };
    }
    
    return result;
}
catch (UserFriendlyException ex)
{
    // Expected errors
    return new { error = ex.Message };
}
catch (Exception ex)
{
    // Unexpected errors
    Logger.Error($"Unexpected: {ex.Message}", ex);
    throw;
}
```

---

## Integration Examples

### Razor Page Handler
```csharp
[AbpAuthorize]
public class AnalysisModel : PageModel
{
    private readonly ImageAgentExecutor _agent;
    public ImageAgentResponseDto Result { get; set; }
    
    [BindProperty]
    public IFormFile ImageFile { get; set; }
    
    public async Task OnPostAsync()
    {
        var bytes = new byte[ImageFile.Length];
        await ImageFile.OpenReadStream().ReadAsync(bytes, 0, bytes.Length);
        
        Result = await _agent.ExecuteImageAnalysisAsync(
            DatasetId,
            bytes,
            ImageFile.FileName,
            "Analyze this image"
        );
    }
}
```

### Service Layer
```csharp
public class ImageService : ApplicationService
{
    public async Task<ImageAgentResponseDto> AnalyzeProductAsync(
        Guid datasetId,
        IFormFile imageFile)
    {
        var bytes = new byte[imageFile.Length];
        using (var stream = imageFile.OpenReadStream())
            await stream.ReadAsync(bytes);
        
        return await _imageAgent.ExecuteImageAnalysisAsync(
            datasetId,
            bytes,
            imageFile.FileName,
            "Analyze this product image"
        );
    }
}
```

---

## Configuration Tips

### API Models Available
- `claude-opus-4-20250514` - Most capable, slower
- `claude-sonnet-4-20250514` - Balanced
- `claude-haiku-4-5-20251001` - Fast, cheaper

### Image Size Recommendations
- **Small analysis:** 512x512 or smaller
- **Standard:** 512x1024
- **Large:** Up to 2048x2048 (may be slow)

### Cost Optimization
```csharp
// Resize large images
private byte[] CompressImage(byte[] imageData, int maxSize = 1024)
{
    // Use ImageSharp or similar to resize
    // Reduces API costs for large images
}
```

---

## Features

? Object detection and classification
? Scene understanding
? Text extraction (OCR)
? Color and composition analysis
? Automatic tag generation
? Confidence scoring
? Batch processing (multi-image)
? Sensitive content detection
? Azure Blob integration
? 7-day SAS URL expiry
? Comprehensive logging

---

## Status

| Item | Status |
|------|--------|
| Implementation | ? Complete |
| Build | ? Successful |
| Tests | ? Ready |
| Documentation | ? Complete |
| Production Ready | ? Yes |

---

## Related Documents

- `IMAGE_AGENT_IMPLEMENTATION_GUIDE.md` - Full documentation
- `AgentTypeConsts.cs` - Agent type definitions
- `AgentResponseDto.cs` - Response DTOs

---

**You're ready to analyze images!** ??
