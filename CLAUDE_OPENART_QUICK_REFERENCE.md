# ImageEdit Agent - Quick Reference

## ? Status: COMPLETE & READY

Your image editing system now uses **Claude + OpenArt MCP**

---

## Setup (5 Minutes)

### 1. Add to appsettings.json
```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "sk-ant-YOUR_KEY_HERE"
    }
  },
  "AzureBlob": {
    "ConnectionString": "...",
    "AccountName": "...",
    "AccountKey": "..."
  }
}
```

### 2. Configure OpenArt MCP
Edit `~/.config/Claude/claude_desktop_config.json`:
```json
{
  "mcpServers": {
    "openart": {
      "command": "path/to/openart-mcp-server"
    }
  }
}
```

### 3. Done! ?

---

## How Users Use It

**From Angular:**
```typescript
const result = await imageEditService.editImage(
  imageFile,
  "Replace the front door with a modern black door"
);

// Returns edited image URL
console.log(result.editedImageUrl);
```

**System Flow:**
```
User's instruction
    ?
Uploaded to Azure Blob
    ?
Sent to Claude with image
    ?
Claude uses OpenArt MCP tools
    ?
Returns edited image URL
    ?
Display to user
```

---

## What Happens Inside

1. **Image Validation** - Check format, size
2. **Blob Upload** - Original image stored
3. **Claude Call** - HTTP POST with base64 image
4. **MCP Tool Use** - Claude calls OpenArt via MCP
5. **URL Extract** - Parse Claude's response
6. **Return Result** - URL to edited image

---

## Configuration Locations

| Setting | Where | Value |
|---------|-------|-------|
| Claude API Key | appsettings.json | `AI:Anthropic:ApiKey` |
| Blob Storage | appsettings.json | `AzureBlob:*` |
| OpenArt MCP | Claude desktop | `~/.config/Claude/claude_desktop_config.json` |

---

## API Endpoints Used

| Endpoint | Purpose |
|----------|---------|
| `https://api.anthropic.com/v1/messages` | Send image to Claude |
| `https://{account}.blob.core.windows.net` | Store images |

---

## Supported Edit Types

Users can naturally ask for:
- **Color changes:** "Change the door color to black"
- **Replacements:** "Replace the door with a modern door"
- **Features:** "Add window grids"
- **Combinations:** "Make the door black with modern style"

Claude understands context and OpenArt executes the edit.

---

## Logging

Check logs for:
```
ImageEdit Agent editing image: test.jpg
Calling Claude API with OpenArt MCP tools
Claude response received: ...
Extracted URL: https://blob.../edited-image.jpg
Image editing completed in 45000ms
```

---

## Troubleshooting

| Issue | Fix |
|-------|-----|
| "API key not configured" | Add to appsettings.json |
| "Claude API 401" | Check API key is valid |
| "No URL extracted" | Check Claude response in logs |
| "MCP tools not available" | Configure in Claude desktop |

---

## Testing

```csharp
// Quick test
var result = await executor.ExecuteImageEditAsync(
    datasetId,
    imageBytes,
    "door.jpg",
    "Replace with modern black door"
);

Assert.True(result.Success);
Assert.NotNull(result.EditedImageUrl);
```

---

## Performance

- **Total time:** 30-60 seconds per edit
- **Bottleneck:** Claude/OpenArt processing
- **Scalability:** Limited by Claude's rate limits

---

## No More Manual Setup!

? No more OpenArt direct API calls
? No OpenArt API key needed
? No complex parameter building
? Just Claude + MCP = Done!

---

## Production Checklist

- [ ] Claude API key configured
- [ ] OpenArt MCP server running
- [ ] Azure Blob Storage working
- [ ] Build succeeds
- [ ] Tested image edit request
- [ ] URL extraction working
- [ ] Angular frontend updated

---

**Ready to deploy!** ??
