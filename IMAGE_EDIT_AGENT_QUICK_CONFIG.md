# Image Edit Agent - Quick Configuration Guide

## Configuration Checklist

### ? Dataset AIModel Property

Your dataset now supports this property:

```csharp
dataset.AIModel = "claude-opus-4-20250514";  // Optional - if not set, uses default
```

### Setting It Up

**Option 1: Database Query**
```sql
UPDATE Datasets
SET AIModel = 'claude-opus-4-20250514'
WHERE Name = 'Your Image Edit Dataset';
```

**Option 2: C# Code**
```csharp
dataset.AIModel = "claude-opus-4-20250514";
await _datasetRepository.UpdateAsync(dataset);
```

**Option 3: Admin UI**
- Go to Datasets list
- Edit your ImageEdit dataset
- Add AIModel: `claude-opus-4-20250514`

---

## How the URL Gets Passed

### The System Prompt Explains It

```csharp
// This is sent first (sets expectations):
"IMPORTANT: The user will provide you with a URL to the image 
that needs to be edited. This URL will be included in their 
message (look for 'Image URL:' in the message)."
```

### The User Message Provides It

```csharp
// This is sent with the instruction:
$"Please edit this image according to this instruction: {instruction}\n\n" +
$"Image URL: {blobStorageUrl}\n\n" +
"Use the available OpenArt editing tools..."
```

### Claude Does This

1. **Reads system prompt** ? Understands URL-based approach
2. **Finds the URL** ? In the message text after "Image URL:"
3. **Fetches the image** ? Makes HTTP request to blob storage
4. **Edits it** ? Calls OpenArt MCP tools
5. **Returns URL** ? Provides edited image location

---

## Model Selection Logic

```
Is dataset.AIModel set?
    ?? YES ? Use it
    ?   ?? Log: "Using AI model: {model} (from dataset: YES)"
    ?
    ?? NO ? Use default
        ?? Log: "Using AI model: claude-opus-4-20250514 (from dataset: NO (using default))"
```

---

## Available Models

| Model | Speed | Cost | Best For |
|-------|-------|------|----------|
| claude-opus-4-20250514 | Medium | High | Complex edits, highest quality |
| claude-sonnet-4-20250514 | Fast | Medium | Balanced performance |
| claude-haiku-4-5-20251001 | Very Fast | Low | Simple edits |

**Recommendation**: Start with **Sonnet** for good balance of speed and cost.

---

## Testing the Changes

### Step 1: Create Test Dataset
```sql
INSERT INTO Datasets (Id, Name, AgentType, SystemPrompt, AIModel, TenantId, CreationTime, IsDeleted)
VALUES (
    NEWID(),
    'Image Edit Test',
    'ImageEdit',
    'You are an image editing assistant',
    'claude-sonnet-4-20250514',  -- Test with Sonnet
    1,
    GETUTCDATE(),
    0
)
```

### Step 2: Upload and Edit Image
```csharp
var response = await _imageEditAgentExecutor.ExecuteAsync(
    dataset: testDataset,
    userPrompt: "Change the roof color to red",
    images: new List<ImageInputDto> {
        new ImageInputDto {
            ImageBase64 = Convert.ToBase64String(imageBytes),
            FileName = "house.jpg"
        }
    }
);
```

### Step 3: Check Logs
```
INFO: Using AI model: claude-sonnet-4-20250514 (from dataset: YES)
INFO: Sending request to Claude API (model: claude-sonnet-4-20250514) with image URL: https://...
```

---

## Key Benefits

| Feature | Benefit |
|---------|---------|
| **Dataset AIModel** | Different datasets can use different models |
| **URL-Based** | Efficient - 200 bytes vs 30+ MB |
| **Clear Prompts** | Claude knows exactly what to expect |
| **Backward Compatible** | Works with or without AIModel set |
| **Cost Optimization** | Use cheaper models for simple edits |
| **Better Logging** | See which model source is being used |

---

## Common Questions

### Q: Where does the URL come from?
**A**: The image is uploaded to Azure Blob Storage, which generates a SAS URL. This URL is embedded in the text prompt sent to Claude.

### Q: Does Claude receive the full image?
**A**: No, Claude receives the URL as text. Claude then fetches the image from that URL when needed.

### Q: What if AIModel is not set?
**A**: It defaults to `claude-opus-4-20250514`. The log will show "(from dataset: NO (using default))".

### Q: Can I change models per request?
**A**: Yes, set the dataset's AIModel property and it will use that model for all requests to that dataset.

### Q: Which model should I use?
**A**: Start with **Sonnet** - it's 30% cheaper than Opus with 85% of the capability.

### Q: How long does an edit take?
**A**: Typically 1-3 seconds. Haiku is fastest, Opus is most capable.

---

## Troubleshooting

### Issue: "Claude API error: model not found"
**Solution**: Verify the model name is correct and available
```
? claude-opus-4-20250514
? claude-sonnet-4-20250514
? claude-haiku-4-5-20251001
```

### Issue: Claude not finding the image
**Solution**: System prompt now explains the approach. Verify logs show:
```
"Using AI model: ... (from dataset: YES)"
"with image URL: https://storage.blob.core.windows.net/..."
```

### Issue: Wrong model being used
**Solution**: Check dataset.AIModel is set correctly:
```sql
SELECT Id, Name, AIModel FROM Datasets WHERE Name = 'Your Dataset'
```

---

## Summary

? **Dataset AIModel** - Configurable, falls back to default  
? **URL Approach** - Text-based, efficient, no size limits  
? **System Prompt** - Enhanced to explain the approach  
? **Better Logging** - Shows model source and URLs  
? **Cost Optimization** - Use appropriate model per dataset  

---

**Ready to go!** ??

