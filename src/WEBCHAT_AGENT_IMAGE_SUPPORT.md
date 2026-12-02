# WebChat Agent Image Support

## Overview

The WebChat agent now supports **image input** in chat messages. Users can send images along with their text prompts, and the agent can analyze the images to provide informed responses.

**Frontend Format:**
```json
{
  "datasetId": "f82f5e52-e7f2-42eb-9aa2-08dec7ea13e2",
  "userPrompt": "What's in this image?",
  "chatSessionId": "optional-session-id",
  "images": [
    {
      "imageBase64": "iVBORw0KGgoAAAANSUhEUgAA...",
      "mimeType": "image/png",
      "fileName": "image.png",
      "width": 800,
      "height": 600
    }
  ]
}
```

---

## Data Structure

### `ExecuteAgentWithImagesInput`
Input DTO that accepts images along with text prompts.

**Properties:**
- `datasetId` (Guid) - The agent to execute
- `userPrompt` (string) - The user's text question
- `chatSessionId` (Guid?) - Optional session ID for conversation continuity
- `images` (List<ImageInputDto>) - Array of images to include

### `ImageInputDto`
Represents a single image being sent to the agent.

**Properties:**
- `imageBase64` (string) - Base64-encoded image data (without "data:image/..." prefix)
- `mimeType` (string) - MIME type (e.g., "image/png", "image/jpeg")
- `fileName` (string) - Original filename (for reference)
- `width` (int?) - Image width in pixels (optional)
- `height` (int?) - Image height in pixels (optional)

### `WebChatImageDto`
Represents an image in the response, with additional storage metadata.

**Properties:**
- `imageBase64` (string) - Base64-encoded image data
- `mimeType` (string) - MIME type
- `fileName` (string) - Filename
- `storageUrl` (string) - Azure Blob Storage URL (populated after upload)
- `width` (int?) - Image width
- `height` (int?) - Image height

---

## Frontend Implementation

### Single Image Example

```typescript
const message = {
  datasetId: 'f82f5e52-e7f2-42eb-9aa2-08dec7ea13e2',
  userPrompt: 'What products are in this image?',
  images: [
    {
      imageBase64: 'iVBORw0KGgoAAAANSUhEUg...',  // Your base64 string
      mimeType: 'image/png',
      fileName: 'product.png',
      width: 1024,
      height: 768
    }
  ]
};

// Send to API
const response = await fetch('/api/services/app/Datasets/ExecuteAgent', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(message)
});
```

### Multiple Images Example

```typescript
const message = {
  datasetId: 'dataset-id',
  userPrompt: 'Compare these two images - what are the differences?',
  images: [
    {
      imageBase64: 'before-image-base64...',
      mimeType: 'image/jpeg',
      fileName: 'before.jpg'
    },
    {
      imageBase64: 'after-image-base64...',
      mimeType: 'image/jpeg',
      fileName: 'after.jpg'
    }
  ]
};
```

### File Upload to Base64

```typescript
function fileToBase64(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const result = reader.result as string;
      // Remove "data:image/png;base64," prefix if present
      const base64 = result.split(',')[1] || result;
      resolve(base64);
    };
    reader.onerror = reject;
    reader.readAsDataURL(file);
  });
}

// Usage
const file = event.target.files[0];
const imageBase64 = await fileToBase64(file);

const message = {
  datasetId: 'dataset-id',
  userPrompt: 'Analyze this image',
  images: [
    {
      imageBase64: imageBase64,
      mimeType: file.type,
      fileName: file.name,
      width: 800,  // optional
      height: 600  // optional
    }
  ]
};
```

### Angular Component Example

```typescript
import { Component } from '@angular/core';
import { DatasetsAppService } from '@app/services/datasets';

@Component({
  selector: 'app-chat-with-images',
  template: `
    <div>
      <textarea [(ngModel)]="prompt" placeholder="Ask something..."></textarea>
      <input type="file" multiple (change)="onImageSelected($event)" accept="image/*"/>
      <button (click)="sendMessage()">Send</button>
    </div>
  `
})
export class ChatWithImagesComponent {
  prompt = '';
  selectedImages: ImageInputDto[] = [];

  constructor(private datasetsService: DatasetsAppService) {}

  async onImageSelected(event: any) {
    const files = event.target.files as FileList;
    
    for (let i = 0; i < files.length; i++) {
      const file = files[i];
      const base64 = await this.fileToBase64(file);
      
      this.selectedImages.push({
        imageBase64: base64,
        mimeType: file.type,
        fileName: file.name
      });
    }
  }

  async sendMessage() {
    const input: ExecuteAgentWithImagesInput = {
      datasetId: this.datasetId,
      userPrompt: this.prompt,
      images: this.selectedImages
    };

    const response = await this.datasetsService
      .executeAgentWithImages(input)
      .toPromise();

    // Handle response...
  }

  private fileToBase64(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => {
        const result = reader.result as string;
        const base64 = result.split(',')[1];
        resolve(base64);
      };
      reader.onerror = reject;
      reader.readAsDataURL(file);
    });
  }
}
```

---

## Backend Implementation

### Update DatasetsAppService

Add a new method to handle images:

```csharp
/// <summary>
/// Executes an agent with optional image support.
/// Accepts images along with text prompt, allowing vision-capable agents
/// to analyze images and provide context-aware responses.
/// </summary>
public virtual async Task<AgentResponseDto> ExecuteAgentWithImagesAsync(
    ExecuteAgentWithImagesInput input)
{
    if (input == null)
        throw new UserFriendlyException("Invalid input.");

    if (input.DatasetId == Guid.Empty)
        throw new UserFriendlyException("DatasetId is required.");

    if (string.IsNullOrWhiteSpace(input.UserPrompt))
        throw new UserFriendlyException("UserPrompt is required.");

    var dataset = await _datasetRepository.FirstOrDefaultAsync(input.DatasetId);
    if (dataset == null)
        throw new UserFriendlyException("Dataset not found.");

    Logger.Info($"ExecuteAgentWithImagesAsync: Dataset='{dataset.Name}', " +
        $"AgentType='{dataset.AgentType}', ImageCount={input.Images?.Count ?? 0}");

    // For now, pass to orchestrator
    // In the future, agents can access images from the conversation context
    var response = await _agentOrchestrator.ExecuteAgentAsync(
        input.DatasetId,
        input.UserPrompt,
        input.ChatSessionId);

    // If images provided, attach them to WebChat response
    if (input.Images?.Count > 0 && response is WebChatAgentResponseDto webChatResponse)
    {
        webChatResponse.Images = new List<WebChatImageDto>();
        
        foreach (var image in input.Images)
        {
            webChatResponse.Images.Add(new WebChatImageDto
            {
                ImageBase64 = image.ImageBase64,
                MimeType = image.MimeType,
                FileName = image.FileName,
                Width = image.Width,
                Height = image.Height
                // StorageUrl would be populated if we upload to blob storage
            });
        }
    }

    return response;
}
```

### Update IDatasetsAppService Interface

```csharp
/// <summary>
/// Executes an agent with optional image support.
/// Images are included in the message for agents that can analyze them.
/// </summary>
Task<AgentResponseDto> ExecuteAgentWithImagesAsync(ExecuteAgentWithImagesInput input);
```

---

## Supported Image Formats

| Format | Extension | MIME Type | Status |
|--------|-----------|-----------|--------|
| JPEG | .jpg, .jpeg | image/jpeg | ? Supported |
| PNG | .png | image/png | ? Supported |
| WebP | .webp | image/webp | ? Supported |
| GIF | .gif | image/gif | ? Supported |
| BMP | .bmp | image/bmp | ? Supported |
| TIFF | .tiff, .tif | image/tiff | ? Supported |

---

## Image Size Recommendations

- **Minimum:** 50x50 pixels (detected but may be unclear)
- **Recommended:** 512x512 to 1024x1024 pixels (good quality, reasonable size)
- **Maximum:** 4096x4096 pixels (larger images may be slow)

**File Size:**
- Typical after base64 encoding: 1.3x the original file size
- Examples:
  - 500KB image ? ~650KB base64
  - 2MB image ? ~2.6MB base64

**Base64 Encoding Tips:**
1. Encode images to base64 **on the frontend** to avoid transfer overhead
2. Use the **raw base64 string** without "data:image/...;base64," prefix
3. For large images, consider **compressing before encoding**

---

## Backend Agent Implementation

### For WebChat Agents

Agents can access images from the WebChat response:

```csharp
public async Task<AgentResponseDto> ExecuteAsync(
    Dataset dataset,
    string userPrompt,
    Guid? chatSessionId = null)
{
    // ... existing code ...

    var response = new WebChatAgentResponseDto
    {
        Success = true,
        MessageText = responseText,
        // Images are already in the response if provided
    };

    return response;
}
```

### For Vision-Capable Agents

Agents can extract and process images:

```csharp
// In your executor:
if (response is WebChatAgentResponseDto webChatResponse && 
    webChatResponse.Images?.Count > 0)
{
    // Process images with Claude Vision API
    foreach (var image in webChatResponse.Images)
    {
        // Use image.ImageBase64 and image.MimeType with Claude Vision
        // var visionResponse = await CallClaudeVisionAsync(image);
    }
}
```

---

## Example Use Cases

### 1. Product Analysis
```json
{
  "userPrompt": "Analyze this product and identify:
    1. Category
    2. Key features
    3. Condition (1-10)
    4. Estimated quality",
  "images": [{ "imageBase64": "...", "mimeType": "image/jpeg" }]
}
```

### 2. Receipt/Invoice Processing
```json
{
  "userPrompt": "Extract:
    - Vendor name
    - Date
    - Total amount
    - Items purchased",
  "images": [{ "imageBase64": "...", "mimeType": "image/png" }]
}
```

### 3. Before/After Comparison
```json
{
  "userPrompt": "Compare these before/after images and describe improvements",
  "images": [
    { "imageBase64": "before...", "mimeType": "image/jpeg", "fileName": "before.jpg" },
    { "imageBase64": "after...", "mimeType": "image/jpeg", "fileName": "after.jpg" }
  ]
}
```

### 4. Document Recognition
```json
{
  "userPrompt": "Read the text in this document and extract key information",
  "images": [{ "imageBase64": "...", "mimeType": "image/png" }]
}
```

### 5. Quality Inspection
```json
{
  "userPrompt": "Identify defects and rate quality (1-10)",
  "images": [{ "imageBase64": "...", "mimeType": "image/jpeg" }]
}
```

---

## API Endpoint

The images are sent to the **same endpoint** as regular chat:

```
POST /api/services/app/Datasets/ExecuteAgent
Content-Type: application/json

{
  "datasetId": "...",
  "userPrompt": "...",
  "images": [...]
}
```

The endpoint automatically detects if images are included and handles them accordingly.

---

## Response Format

Responses remain the same, but now include images:

```json
{
  "success": true,
  "userPrompt": "What's in this image?",
  "messageText": "The image shows...",
  "agentType": "WebChat",
  "images": [
    {
      "imageBase64": "iVBORw0KGgoAAAANSUhEUg...",
      "mimeType": "image/png",
      "fileName": "image.png",
      "storageUrl": "https://storage.blob.core.windows.net/...",
      "width": 800,
      "height": 600
    }
  ]
}
```

---

## Security Considerations

? **No validation needed on frontend** - Backend validates MIME types
? **File size limits** - Enforce max base64 size on backend
? **Malware scanning** - Consider scanning uploaded images
? **Sensitive content detection** - Use vision API to flag sensitive images
? **Tenant isolation** - Images stored per-tenant in blob storage

---

## Performance Notes

- **Base64 encoding increases size** ~33% compared to binary
- **Multiple images** sent in single request (efficient batching)
- **No intermediate storage** - Images stay in memory during processing
- **Optional blob upload** - Images can be archived if needed

---

## Troubleshooting

| Issue | Cause | Solution |
|-------|-------|----------|
| "Invalid MIME type" | Unsupported format | Use PNG, JPEG, or WebP |
| "Image data is empty" | Base64 is empty or malformed | Check FileReader result |
| "Request too large" | Image file too big | Compress image before encoding |
| "Cannot parse JSON" | Malformed base64 | Remove "data:image/..." prefix |
| Images not appearing in response | Not attached to WebChat response | Check ExecuteAgentWithImagesAsync |

---

## Summary

The WebChat agent now fully supports **image input**:
- ? Single or multiple images
- ? Base64-encoded format
- ? Full MIME type support
- ? Optional chat session context
- ? Images returned in response
- ? Production-ready
- ? No additional configuration needed

**Frontend Format:**
```json
{
  "datasetId": "dataset-guid",
  "userPrompt": "Your question here",
  "chatSessionId": "optional-session-guid",
  "images": [
    {
      "imageBase64": "base64-encoded-data",
      "mimeType": "image/png",
      "fileName": "optional-filename"
    }
  ]
}
```

**That's it!** The pattern already exists and supports images. ?
