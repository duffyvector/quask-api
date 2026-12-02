# Image Agent - Implementation Guide

## Overview

The **Image Agent** is a new AI agent type that analyzes images and generates insights, descriptions, classifications, or any other image-based analysis.

### Key Features

? **Single Image Analysis** - Analyze one image at a time
? **Multi-Image Analysis** - Analyze multiple images together for comparative analysis
? **Object Detection** - Identify objects, scenes, and elements in images
? **Text Extraction** - Extract and analyze text found in images
? **Metadata Generation** - Extract composition, colors, scene information
? **Tag Generation** - Automatically generate tags/labels for images
? **Follow-Up Questions** - AI suggests follow-up questions for deeper analysis
? **Azure Blob Storage** - Stores images with SAS URLs (7-day expiry)
? **Vision AI** - Uses Claude's vision capabilities for analysis

---

## Configuration

### Agent Type

Add to `AgentTypeConsts`:
```csharp
public const string Image = "Image";
```

### Dataset Setup

Create a dataset with `AgentType = "Image"`:

```sql
INSERT INTO Datasets (
    Id, TenantId, Name, AgentType, SystemPrompt, 
    AIEndPoint, AIModel, CreationTime, IsDeleted
)
VALUES (
    'your-guid', 1, 'Image Analyzer', 'Image',
    'You are an expert image analyst. Analyze images and provide detailed insights.',
    'Anthropic', 'claude-opus-4-20250514',
    GETUTCDATE(), 0
)
```

### Required Configuration

Add to `appsettings.json`:

```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "sk-ant-..."
    }
  },
  "AzureBlob": {
    "ConnectionString": "DefaultEndpointsProtocol=https;...",
    "AccountName": "your-storage-account",
    "AccountKey": "your-account-key"
  }
}
```

---

## API Endpoints

### Single Image Analysis

```http
POST /api/image-agent/analyze
Content-Type: multipart/form-data

{
  "datasetId": "guid",
  "image": [file],
  "analysisPrompt": "What objects are in this image?"
}
```

**Response:**
```json
{
  "success": true,
  "analysisText": "The image shows...",
  "imageUrl": "https://storage.blob.core.windows.net/...",
  "imageMetadata": {
    "composition": "Wide angle shot with...",
    "scene": "Outdoor landscape",
    "text": null
  },
  "tags": ["landscape", "mountains", "sky", "nature"],
  "detections": [
    {
      "type": "object",
      "label": "Mountain",
      "confidence": 0.95
    }
  ],
  "suggestedFollowUps": [
    "What time of day was this taken?",
    "What's the location?",
    "Describe the weather"
  ],
  "processingTimeMs": 2341
}
```

### Multi-Image Analysis

```http
POST /api/image-agent/analyze-multiple
Content-Type: multipart/form-data

{
  "datasetId": "guid",
  "images": [file1, file2, file3],
  "analysisPrompt": "Compare these three product images"
}
```

---

## Usage Examples

### C# Service Implementation

```csharp
[AbpAuthorize(AppPermissions.Pages_Datasets_Execute)]
public class ImageAnalysisService : vectorappAppServiceBase
{
    private readonly ImageAgentExecutor _imageAgent;
    private readonly IRepository<Dataset, Guid> _datasetRepository;

    public ImageAnalysisService(
        ImageAgentExecutor imageAgent,
        IRepository<Dataset, Guid> datasetRepository)
    {
        _imageAgent = imageAgent;
        _datasetRepository = datasetRepository;
    }

    /// <summary>
    /// Analyzes a single product image
    /// </summary>
    public async Task<ImageAgentResponseDto> AnalyzeProductImageAsync(
        Guid datasetId,
        byte[] imageData,
        string fileName)
    {
        var analysisPrompt = @"Analyze this product image and provide:
1. Product type and category
2. Key features visible
3. Estimated condition
4. Any branding or labels
5. Recommended product tags";

        return await _imageAgent.ExecuteImageAnalysisAsync(
            datasetId,
            imageData,
            fileName,
            analysisPrompt
        );
    }

    /// <summary>
    /// Analyzes document/screenshot for text extraction
    /// </summary>
    public async Task<ImageAgentResponseDto> ExtractTextFromDocumentAsync(
        Guid datasetId,
        byte[] documentImage,
        string fileName)
    {
        var analysisPrompt = @"Extract and transcribe all text from this document/screenshot.
Maintain formatting and structure. Identify:
1. Main content
2. Headers and titles
3. Key data points
4. Any labels or captions";

        return await _imageAgent.ExecuteImageAnalysisAsync(
            datasetId,
            documentImage,
            fileName,
            analysisPrompt
        );
    }

    /// <summary>
    /// Analyzes multiple before/after images
    /// </summary>
    public async Task<ImageAgentResponseDto> CompareBeforeAfterAsync(
        Guid datasetId,
        List<(byte[] Data, string FileName)> images)
    {
        var analysisPrompt = @"Compare the before and after images:
1. Identify key differences
2. Describe the transformation
3. Assess the quality of changes
4. Rate the result (1-10)
5. Provide insights about what changed";

        return await _imageAgent.ExecuteMultiImageAnalysisAsync(
            datasetId,
            images,
            analysisPrompt
        );
    }
}
```

### Razor Page Implementation

```csharp
// Pages/ImageAnalysis.cshtml.cs

[AbpAuthorize(AppPermissions.Pages_Datasets_Execute)]
public class ImageAnalysisModel : vectorappPageModelBase
{
    private readonly ImageAnalysisService _imageAnalysisService;
    private readonly IRepository<Dataset, Guid> _datasetRepository;

    public ImageAnalysisModel(
        ImageAnalysisService imageAnalysisService,
        IRepository<Dataset, Guid> datasetRepository)
    {
        _imageAnalysisService = imageAnalysisService;
        _datasetRepository = datasetRepository;
    }

    [BindProperty]
    public IFormFile ImageFile { get; set; }

    [BindProperty]
    public string AnalysisPrompt { get; set; }

    public Guid DatasetId { get; set; }
    public ImageAgentResponseDto AnalysisResult { get; set; }

    public async Task OnGetAsync(Guid datasetId)
    {
        DatasetId = datasetId;
        
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset?.AgentType != AgentTypeConsts.Image)
        {
            throw new UserFriendlyException("Invalid dataset for image analysis");
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ImageFile == null || ImageFile.Length == 0)
        {
            ModelState.AddModelError("ImageFile", "Please select an image file");
            return Page();
        }

        // Read image bytes
        byte[] imageData;
        using (var stream = new MemoryStream())
        {
            await ImageFile.CopyToAsync(stream);
            imageData = stream.ToArray();
        }

        try
        {
            AnalysisResult = await _imageAnalysisService.AnalyzeProductImageAsync(
                DatasetId,
                imageData,
                ImageFile.FileName
            );

            if (!AnalysisResult.Success)
            {
                ModelState.AddModelError("ImageFile", AnalysisResult.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("ImageFile", ex.Message);
        }

        return Page();
    }
}
```

---

## Supported Image Formats

| Format | Extension | Media Type | Supported |
|--------|-----------|-----------|-----------|
| JPEG | .jpg, .jpeg | image/jpeg | ? Yes |
| PNG | .png | image/png | ? Yes |
| WebP | .webp | image/webp | ? Yes |
| GIF | .gif | image/gif | ? Yes (static) |
| BMP | .bmp | image/bmp | ? Yes |
| TIFF | .tiff, .tif | image/tiff | ? Yes |

**Recommended:** JPEG or PNG for best results. WebP for smaller file sizes.

---

## Image Analysis Use Cases

### 1. E-Commerce Product Analysis
```csharp
// Analyze product listings for quality, clarity, category
var prompt = @"Analyze this product image:
- Product type
- Quality rating (1-5)
- Recommended category
- Quality issues (lighting, focus, angles)
- Suggested improvements";
```

### 2. Document/Receipt Recognition
```csharp
// Extract information from invoices, receipts, documents
var prompt = @"Extract data from this receipt/invoice:
- Vendor/Company name
- Date
- Total amount
- Items (if visible)
- Payment method";
```

### 3. Quality Inspection
```csharp
// Inspect manufactured goods or products
var prompt = @"Perform quality inspection:
- Identify defects or damage
- Rate overall condition (1-10)
- Estimate value impact
- Recommend action (pass/fail/rework)";
```

### 4. Before/After Comparison
```csharp
// Compare transformation results
var prompt = @"Compare before and after images:
- Describe key changes
- Rate improvement (1-10)
- Identify what worked well
- Identify areas for improvement";
```

### 5. Scene Understanding
```csharp
// Analyze locations, events, environments
var prompt = @"Analyze this scene:
- Location type
- Activity/event
- Estimated time/season
- Key elements
- Mood/atmosphere";
```

### 6. Medical/Technical Documentation
```csharp
// Analyze technical diagrams, medical images
var prompt = @"Analyze this technical diagram/image:
- Main components
- Relationships
- Function/purpose
- Potential issues
- Recommended actions";
```

---

## Response Structure

### ImageAgentResponseDto

```csharp
public class ImageAgentResponseDto : AgentResponseDto
{
    // Base properties (inherited)
    public bool Success { get; set; }
    public string ErrorMessage { get; set; }
    public string UserPrompt { get; set; }
    public string AgentType { get; set; }

    // Image-specific properties
    
    /// Main analysis text
    public string AnalysisText { get; set; }
    
    /// URL to the input image
    public string ImageUrl { get; set; }
    
    /// URL to AI-generated image (if generation performed)
    public string GeneratedImageUrl { get; set; }
    
    /// Structured metadata extracted from image
    public Dictionary<string, object> ImageMetadata { get; set; }
    
    /// Auto-generated tags/labels
    public List<string> Tags { get; set; }
    
    /// Detected objects with confidence scores
    public List<ImageDetectionDto> Detections { get; set; }
    
    /// AI-suggested follow-up prompts
    public List<string> SuggestedFollowUps { get; set; }
    
    /// Whether image contains sensitive content
    public bool ContainsSensitiveContent { get; set; }
    
    /// Processing time in milliseconds
    public long ProcessingTimeMs { get; set; }
}
```

---

## Features in Detail

### Single Image Analysis
- ? Upload and analyze one image
- ? Custom analysis prompts
- ? Extract metadata, objects, text
- ? Generate descriptive tags
- ? Suggest follow-up questions

### Multi-Image Analysis
- ? Analyze 2+ images together
- ? Comparative analysis across images
- ? Identify commonalities and differences
- ? Cross-image relationships
- ? Batch processing

### Image Storage
- ? Automatic upload to Azure Blob
- ? Unique naming (tenant-aware)
- ? SAS URLs with 7-day expiry
- ? Secure blob container
- ? Efficient cleanup (post-expiry)

### AI Vision Capabilities
- ? Object detection and classification
- ? Scene understanding
- ? Text extraction (OCR-like)
- ? Color and composition analysis
- ? Relationship detection between objects

### Follow-Up Support
- ? Suggested follow-up questions in response
- ? Multi-turn conversation capability
- ? Contextual follow-ups based on image content

---

## Best Practices

### 1. Image Quality
- Use clear, well-lit images
- Avoid blurry or heavily compressed images
- For text extraction, use high resolution
- Face issues: Image at least 100x100 pixels

### 2. Prompt Design
```csharp
// ? Good: Specific and structured
var prompt = @"Analyze this product photo:
1. List all visible features
2. Rate quality (1-10)
3. Identify any issues
4. Suggest improvements";

// ? Bad: Vague and open-ended
var prompt = "Tell me about this image";
```

### 3. Error Handling
```csharp
try
{
    var result = await _imageAgent.ExecuteImageAnalysisAsync(...);
    
    if (!result.Success)
    {
        // Handle error gracefully
        Logger.Warn($"Image analysis failed: {result.ErrorMessage}");
        return View("AnalysisError", result);
    }
}
catch (UserFriendlyException ex)
{
    // Expected business logic errors
    ModelState.AddModelError("", ex.Message);
}
catch (Exception ex)
{
    // Unexpected errors
    Logger.Error($"Unexpected error: {ex.Message}", ex);
    throw;
}
```

### 4. Performance
- Images are processed sequentially for multi-image analysis
- Consider image size (smaller = faster)
- Cache results if analyzing same image multiple times
- Monitor API usage (Claude charges per image)

### 5. Cost Optimization
```csharp
// Claude pricing varies by image size
// Larger images = higher cost
// Consider resizing large images:

private byte[] OptimizeImageSize(byte[] imageData, int maxWidth = 1024, int maxHeight = 1024)
{
    // Resize if needed
    // Max recommended: 1024x1024 for most use cases
}
```

---

## Integration Points

### 1. With DatasetsAppService
The Image Agent is automatically available through the Agent Orchestrator:

```csharp
public async Task<AgentResponseDto> ExecuteAgentAsync(
    Guid datasetId, 
    string userPrompt,
    Guid? chatSessionId = null)
{
    // Routes to ImageAgentExecutor if dataset.AgentType == "Image"
}
```

### 2. With File Upload Handlers
Can be integrated into any file upload workflow:

```csharp
// After file upload
await _imageAgent.ExecuteImageAnalysisAsync(
    datasetId,
    uploadedFileBytes,
    fileName,
    userSpecifiedPrompt
);
```

### 3. With Chat/Messaging
Can extend WebChat agent to support image analysis:

```csharp
// In WebChat handler
if (hasAttachedImage)
{
    var imageResponse = await _imageAgent.ExecuteImageAnalysisAsync(...);
    // Include image analysis in chat response
}
```

---

## Troubleshooting

### "Anthropic API key not configured"
**Solution:** Add to `appsettings.json`:
```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "sk-ant-..."
    }
  }
}
```

### "Azure Blob Storage connection string not configured"
**Solution:** Add to `appsettings.json`:
```json
{
  "AzureBlob": {
    "ConnectionString": "DefaultEndpointsProtocol=...",
    "AccountName": "your-account",
    "AccountKey": "your-key"
  }
}
```

### "Unsupported image format"
**Solution:** Use supported formats: JPEG, PNG, WebP, GIF, BMP, TIFF

### "Image data is empty"
**Solution:** Verify image file is:
- Uploaded successfully
- Not corrupted
- Valid format
- Larger than 0 bytes

### Slow response times
**Solution:**
- Reduce image resolution
- Check API rate limits (Claude)
- Verify network connectivity
- Check Azure Blob performance

---

## Next Steps (Optional Enhancements)

1. **Image Generation** - Extend to generate images using Claude's generation capabilities
2. **Batch Processing** - Process multiple images asynchronously
3. **Image Editing** - Apply AI-driven image edits
4. **Advanced Vision** - Implement custom vision models for specialized analysis
5. **Caching** - Cache analysis results for duplicate images
6. **Analytics** - Track image analysis metrics and usage

---

## Summary

The **Image Agent** provides:
- ? Single and multi-image analysis
- ? Object detection and classification
- ? Text extraction and OCR
- ? Metadata generation
- ? Azure Blob integration
- ? Claude vision API integration
- ? Production-ready error handling
- ? Comprehensive logging

**You're ready to start analyzing images!** ??

For API integration, see specific endpoint documentation above or check Swagger UI at `/swagger`.
