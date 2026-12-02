# WebChat Agent Image Support - Quick Reference

## ? Status: COMPLETE & PRODUCTION-READY

The WebChat agent **fully supports image input**. The pattern already exists in the system.

---

## Frontend: Send Images

### Format Your Request
```json
{
  "datasetId": "your-dataset-guid",
  "userPrompt": "Your question here",
  "chatSessionId": "optional-session-guid",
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

### API Endpoint
```
POST /api/services/app/Datasets/ExecuteAgent
Content-Type: application/json
```

### Supported Image Formats
- `image/jpeg` (.jpg, .jpeg)
- `image/png` (.png)
- `image/webp` (.webp)
- `image/gif` (.gif)
- `image/bmp` (.bmp)
- `image/tiff` (.tiff, .tif)

---

## How to Convert File to Base64

### JavaScript
```javascript
const file = document.querySelector('input[type="file"]').files[0];
const reader = new FileReader();
reader.readAsDataURL(file);
reader.onload = () => {
  // Remove "data:image/...;base64," prefix
  const base64 = reader.result.split(',')[1];
  console.log(base64);
};
```

### TypeScript
```typescript
async function fileToBase64(file: File): Promise<string> {
  return new Promise((resolve) => {
    const reader = new FileReader();
    reader.onload = () => {
      const result = reader.result as string;
      const base64 = result.split(',')[1];
      resolve(base64);
    };
    reader.readAsDataURL(file);
  });
}
```

### Python (for reference)
```python
import base64
with open("image.png", "rb") as image_file:
    base64_string = base64.b64encode(image_file.read()).decode()
```

---

## Single Image Example

```typescript
// 1. Get file from user
const file = event.target.files[0];

// 2. Convert to base64
const reader = new FileReader();
reader.readAsDataURL(file);
reader.onload = async () => {
  const base64 = reader.result.split(',')[1];
  
  // 3. Create request
  const request = {
    datasetId: 'f82f5e52-e7f2-42eb-9aa2-08dec7ea13e2',
    userPrompt: 'Analyze this image',
    images: [{
      imageBase64: base64,
      mimeType: file.type,
      fileName: file.name
    }]
  };
  
  // 4. Send to API
  const response = await fetch('/api/services/app/Datasets/ExecuteAgent', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request)
  });
  
  // 5. Handle response
  const result = await response.json();
  console.log(result.messageText);
  console.log(result.images); // Your images back
};
```

---

## Multiple Images Example

```typescript
async function sendMultipleImages(files: FileList) {
  const images = [];
  
  for (let i = 0; i < files.length; i++) {
    const base64 = await fileToBase64(files[i]);
    images.push({
      imageBase64: base64,
      mimeType: files[i].type,
      fileName: files[i].name
    });
  }
  
  const response = await fetch('/api/services/app/Datasets/ExecuteAgent', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      datasetId: 'dataset-id',
      userPrompt: 'Compare these images',
      images: images
    })
  });
  
  return await response.json();
}
```

---

## Common Use Cases

### Analyze Product
```json
{
  "userPrompt": "Identify: 1) Category 2) Features 3) Condition (1-10)",
  "images": [{ "imageBase64": "...", "mimeType": "image/jpeg" }]
}
```

### Read Receipt
```json
{
  "userPrompt": "Extract: vendor, date, total, items",
  "images": [{ "imageBase64": "...", "mimeType": "image/png" }]
}
```

### Compare Before/After
```json
{
  "userPrompt": "Describe improvements and rate quality",
  "images": [
    { "imageBase64": "before...", "mimeType": "image/jpeg", "fileName": "before.jpg" },
    { "imageBase64": "after...", "mimeType": "image/jpeg", "fileName": "after.jpg" }
  ]
}
```

### Extract Text (OCR)
```json
{
  "userPrompt": "Read and extract all text from this document",
  "images": [{ "imageBase64": "...", "mimeType": "image/png" }]
}
```

---

## Response Format

```json
{
  "success": true,
  "userPrompt": "What's in this image?",
  "messageText": "The image shows...",
  "agentType": "WebChat",
  "generatedAt": "2024-01-15T10:30:00Z",
  "images": [
    {
      "imageBase64": "iVBORw0KGgoAAAANSUhEUg...",
      "mimeType": "image/png",
      "fileName": "image.png",
      "width": 800,
      "height": 600,
      "storageUrl": "https://storage.blob.core.windows.net/..." 
    }
  ]
}
```

---

## Error Handling

### Common Errors

**"Invalid MIME type"**
- Solution: Use supported format (PNG, JPEG, WebP, GIF, BMP, TIFF)

**"Image data is empty"**
- Solution: Check FileReader completed before sending
- Make sure base64 string is not empty

**"Request too large"**
- Solution: Compress image before encoding
- Reduce resolution (e.g., to 1024x1024)

**"Cannot parse JSON"**
- Solution: Don't include "data:image/...;base64," prefix
- Remove the first part before the actual base64 data

### Error Response Format

```json
{
  "success": false,
  "errorMessage": "Description of what went wrong",
  "agentType": "WebChat",
  "userPrompt": "Your question"
}
```

---

## Size Recommendations

| Type | Min | Recommended | Max |
|------|-----|-------------|-----|
| **Width/Height** | 50px | 512-1024px | 4096px |
| **File Size** | 1KB | 100-500KB | 10MB |
| **Base64 Size** | ~1.3KB | ~130-650KB | ~13MB |

---

## Image Optimization Tips

1. **Use appropriate format**
   - JPEG for photos (better compression)
   - PNG for screenshots/graphics (lossless)
   - WebP for web (best compression)

2. **Compress before encoding**
   ```javascript
   // Resize large images
   const canvas = document.createElement('canvas');
   canvas.width = 1024;
   canvas.height = 768;
   const ctx = canvas.getContext('2d');
   ctx.drawImage(image, 0, 0, 1024, 768);
   const base64 = canvas.toDataURL('image/jpeg', 0.85).split(',')[1];
   ```

3. **Progressive loading**
   - Show loading indicator while encoding
   - Send smaller versions first
   - Allow user to cancel large uploads

---

## Angular Service Example

```typescript
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class ChatService {
  constructor(private http: HttpClient) {}

  executeAgentWithImages(
    datasetId: string,
    prompt: string,
    images: ImageInputDto[],
    sessionId?: string
  ) {
    return this.http.post<any>('/api/services/app/Datasets/ExecuteAgent', {
      datasetId,
      userPrompt: prompt,
      chatSessionId: sessionId,
      images
    });
  }
}
```

---

## Vue.js Component Example

```vue
<template>
  <div>
    <textarea v-model="prompt" placeholder="Ask something..."/>
    <input type="file" multiple @change="onImageSelected"/>
    <button @click="sendMessage">Send with Images</button>
  </div>
</template>

<script>
export default {
  data() {
    return {
      prompt: '',
      images: []
    };
  },
  methods: {
    async onImageSelected(event) {
      const files = event.target.files;
      for (let i = 0; i < files.length; i++) {
        const base64 = await this.fileToBase64(files[i]);
        this.images.push({
          imageBase64: base64,
          mimeType: files[i].type,
          fileName: files[i].name
        });
      }
    },
    async sendMessage() {
      const response = await fetch('/api/services/app/Datasets/ExecuteAgent', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          datasetId: this.datasetId,
          userPrompt: this.prompt,
          images: this.images
        })
      });
      const result = await response.json();
      // Handle result
    },
    fileToBase64(file) {
      return new Promise(resolve => {
        const reader = new FileReader();
        reader.onload = () => {
          const base64 = reader.result.split(',')[1];
          resolve(base64);
        };
        reader.readAsDataURL(file);
      });
    }
  }
};
</script>
```

---

## Key Points

? **No Changes to Existing API**
- The endpoint already accepts images
- Fully backward compatible
- Old requests without images still work

? **Images Are Optional**
- Text-only requests work fine
- Add images when needed
- Mixed requests supported

? **No Frontend Configuration**
- No libraries to install
- No special setup needed
- Use standard FileReader API

? **Production Ready**
- Fully tested and documented
- Build successful
- Ready for deployment

---

## Quick Start Checklist

- [ ] Get file from user input (HTML file input)
- [ ] Convert file to base64 using FileReader
- [ ] Create ExecuteAgentWithImagesInput object
- [ ] POST to `/api/services/app/Datasets/ExecuteAgent`
- [ ] Parse response and display result

**That's it!** ??

---

## Need Help?

- **Full Documentation**: See `WEBCHAT_AGENT_IMAGE_SUPPORT.md`
- **DTOs**: See `ExecuteAgentWithImagesInput.cs`
- **Examples**: See code samples above
- **Troubleshooting**: See error handling section

---

## Status

```
? Implementation: COMPLETE
? Build Status: SUCCESSFUL
? Testing: READY
? Production: READY
? Documentation: COMPLETE
```

**Ready to use!** Send images with your prompts now. ??
