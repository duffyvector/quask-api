# VisionMaskAgent - AI Model Recommendation & Implementation Guide

## Executive Summary

For a **VisionMaskAgent** in Azure using your Foundry endpoint, I recommend a **hybrid approach**:

### Primary Recommendation: **Azure Computer Vision API (v4.0)**
- **Best for masking**: Native segmentation, semantic/instance segmentation
- **Output**: Mask coordinates, confidence scores, category labels
- **Why**: Purpose-built for vision tasks, excellent for segmentation, native Azure integration

### Secondary Option: **Claude 3.5 Sonnet** (via your Anthropic setup)
- **Best for**: Rich semantic analysis + mask generation via instruction
- **When to use**: If you want combined analysis + masking in one call
- **Trade-off**: Slower, more expensive than dedicated vision APIs

### Do NOT Use: ~~Azure Foundry FLUX.2~~ 
- **Why**: FLUX.2 is for image generation (creates new images), not vision/segmentation
- **Your Foundry setup** is perfect for ImageEditAgent but wrong for masking

---

## Detailed Analysis

### Your Current Setup
```
? Azure Foundry (FLUX.2 Pro)  ? ImageEditAgent (generation)
? Azure OpenAI (GPT-4o)       ? ImageAgent (analysis)
? Anthropic Claude            ? ImageAgent (vision analysis)
? Azure Blob Storage          ? Image hosting
? NO Segmentation/Masking API ? Need to add!
```

---

## Option 1: Azure Computer Vision API (RECOMMENDED) ?

### Why This is Best for VisionMaskAgent

**What it does:**
- Semantic segmentation (room types, materials, colors)
- Instance segmentation (separate "doors", "windows")
- Object detection with bounding boxes
- Background separation
- Figure-ground analysis

**Output Format:**
```json
{
  "images": [
    {
      "recognizedObjects": [
        {
          "objectProperty": {
            "name": "door",
            "confidence": 0.95
          },
          "rectangle": {
            "x": 100,
            "y": 150,
            "w": 50,
            "h": 120
          }
        },
        {
          "objectProperty": {
            "name": "window",
            "confidence": 0.87
          },
          "rectangle": {
            "x": 200,
            "y": 80,
            "w": 80,
            "h": 60
          }
        }
      ]
    }
  ]
}
```

**Advantages:**
- ? Purpose-built for vision segmentation
- ? Native to Azure (no extra config needed)
- ? Fast (200-500ms per image)
- ? Cheap ($1-2 per 1,000 calls)
- ? Excellent confidence scores
- ? Already integrated patterns in your codebase

**Disadvantages:**
- ? Requires separate API call
- ? Different endpoint/authentication than other services

**Setup:**
```csharp
// Add to appsettings.json
"AzureComputerVision": {
  "Endpoint": "https://<your-region>.api.cognitive.microsoft.com/",
  "ApiKey": "<your-api-key>"
}

// API endpoint
POST https://{endpoint}/vision/v4.0/detect

// Required headers
Ocp-Apim-Subscription-Key: {key}
Content-Type: application/octet-stream
```

---

## Option 2: Claude 3.5 Sonnet (HYBRID) ??

### For Rich Analysis + Masking

**What it does:**
- Vision analysis + semantic understanding
- Generates mask descriptions
- Explains "why" objects are masked
- Sophisticated object relationships

**Prompt Example:**
```
Analyze this image and provide comprehensive masking information.

For each distinct object/region, provide:
1. Object name/category
2. Location (coordinates or description)
3. Confidence (0-100%)
4. Color/texture properties
5. Relationship to other objects

Format as JSON with fields:
- masks: array of mask objects
- metadata: color analysis, lighting, etc.
```

**Advantages:**
- ? Rich semantic understanding
- ? Combined analysis + masking
- ? Already integrated (you have API keys)
- ? Better at complex scenes
- ? Natural language explanations

**Disadvantages:**
- ? Slower (8-15 seconds vs 200-500ms)
- ? More expensive ($1.80 per 1M input tokens)
- ? Overkill if you just need coordinates
- ? Less precise mask boundaries

---

## Option 3: Azure OpenAI GPT-4o with Vision (OKAY)

### For Vision Analysis at Scale

**Advantages:**
- ? Already configured in your setup
- ? Vision capabilities built-in
- ? Fast (2-4 seconds)
- ? Good for batch processing

**Disadvantages:**
- ? Less specialized than Computer Vision API
- ? More expensive than dedicated vision API
- ? Not designed for precise segmentation

**When to use:**
- If you want standardized Azure-only solution
- If GPT-4o is already handling your other tasks

---

## FINAL RECOMMENDATION

### For VisionMaskAgent, Use This Stack:

```
???????????????????????????????????????????????????????
? VisionMaskAgent Architecture                        ?
???????????????????????????????????????????????????????
?                                                     ?
?  Input: Image (from Blob Storage)                   ?
?    ?                                                ?
?  [1] Upload to Blob Storage (if needed)             ?
?    ?                                                ?
?  [2] Generate Cache Key                             ?
?    ?                                                ?
?  [3] Check Cache (Redis)                            ?
?    ?? HIT: Return cached result <100ms              ?
?    ?? MISS: Continue...                             ?
?    ?                                                ?
?  [4] Call Azure Computer Vision API                 ?
?    ?   POST /vision/v4.0/detect                     ?
?    ?   ?? objectDetection=true                      ?
?    ?   ?? visualFeatures=objects                    ?
?    ?                                                ?
?  [5] Parse Mask Data                                ?
?    ?   ?? Extract objects                           ?
?    ?   ?? Calculate confidence                      ?
?    ?   ?? Normalize coordinates                     ?
?    ?   ?? Enrich metadata                           ?
?    ?                                                ?
?  [6] Store in Cache                                 ?
?    ?                                                ?
?  Output: VisionMaskResponseDto                      ?
?    {                                                ?
?      masks: [ { name, coords, confidence } ],       ?
?      metadata: { width, height, colorSpace },       ?
?      processingTimeMs: 245                          ?
?    }                                                ?
?                                                     ?
???????????????????????????????????????????????????????
```

### Implementation Roadmap

**Phase 1 (Week 1): Setup**
- [ ] Get Azure Computer Vision API key
- [ ] Add to appsettings.json
- [ ] Create VisionMaskResponseDto
- [ ] Create IMaskAgentExecutor interface

**Phase 2 (Week 1-2): Core Implementation**
- [ ] Create VisionMaskAgentExecutor.cs
- [ ] Implement Azure Computer Vision integration
- [ ] Add caching with GenericAgentCacheManager
- [ ] JSON parsing for mask output
- [ ] Error handling

**Phase 3 (Week 2): Enhancement**
- [ ] Add markdown synopsis generation
- [ ] Metadata enrichment (colors, properties)
- [ ] Multi-image support
- [ ] Unit tests

**Phase 4 (Week 2-3): Integration**
- [ ] Register in DI container
- [ ] Add to AgentExecutorFactory
- [ ] Create API endpoint
- [ ] Swagger documentation

---

## Cost Comparison

For 1,000 image mask operations:

| Service | Cost | Speed | Quality |
|---------|------|-------|---------|
| **Azure Computer Vision** | $1.00 | 250ms | ????? |
| Claude 3.5 Sonnet | $1.80 | 10s | ???? |
| GPT-4o (Vision) | $3.00 | 4s | ??? |
| FLUX.2 Pro | N/A | 3-5s | ? Wrong task |

---

## Next Steps

Would you like me to:

1. **Create VisionMaskAgentExecutor.cs** with Azure Computer Vision integration?
2. **Add appsettings configuration** for Computer Vision API?
3. **Create VisionMaskResponseDto** matching your existing patterns?
4. **Show you how to get the API key** from Azure?

I recommend **Option 1: Azure Computer Vision API** because:
- ? Perfect fit for masking/segmentation
- ? Fastest (200-500ms)
- ? Cheapest ($1/1000 calls)
- ? Highest accuracy for boundaries
- ? Native Azure integration
- ? Reuses your existing infrastructure

Let me know which option you'd like to proceed with!
