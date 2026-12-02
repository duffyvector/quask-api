# Image Edit Agent - URL Flow Visualization

## The Complete Request Flow

### What Happens Step by Step

```
STEP 1: User Uploads Image
?????????????????????????????????????????????????????????????????????????????
User provides:
  - Image bytes (e.g., 29 MB house photo)
  - Filename (e.g., "my_house.jpg")
  - Edit instruction (e.g., "Change roof color to red")
  
? Image converted to bytes
? Image uploaded to Azure Blob Storage
? SAS URL generated: 
  https://storage.blob.core.windows.net/original/
  tenant_1_20250624_143022_abc123_my_house.jpg?sv=2024-02-02&...


STEP 2: Dataset Model Selected
?????????????????????????????????????????????????????????????????????????????
Code checks: Does dataset.AIModel have a value?

IF dataset.AIModel = "claude-opus-4-20250514" (configured)
   ? Use that model
   ? Log: "Using AI model: claude-opus-4-20250514 (from dataset: YES)"

IF dataset.AIModel is empty/null
   ? Use default: "claude-opus-4-20250514"
   ? Log: "Using AI model: claude-opus-4-20250514 (from dataset: NO (using default))"


STEP 3: System Prompt Built
?????????????????????????????????????????????????????????????????????????????
This tells Claude HOW to work:

???????????????????????????????????????????????????????????????????
? "You are an image editing assistant with access to OpenArt's   ?
?  image editing tools via MCP. Your task is to edit images       ?
?  according to user instructions using the available OpenArt     ?
?  MCP tools.                                                     ?
?                                                                 ?
?  IMPORTANT: The user will provide you with a URL to the        ?
?  image that needs to be edited.                                ?
?                                                                 ?
?  This URL will be included in their message                    ?
?  (look for 'Image URL:' in the message).                       ?
?                                                                 ?
?  Fetch the image from this URL, perform the requested          ?
?  edits using the OpenArt MCP tools, and return the URL         ?
?  of the edited image when complete."                           ?
???????????????????????????????????????????????????????????????????


STEP 4: User Message Built WITH the URL
?????????????????????????????????????????????????????????????????????????????
This tells Claude WHAT to do AND provides the image:

???????????????????????????????????????????????????????????????????
? Please edit this image according to this instruction:           ?
? Change the roof color to red                                   ?
?                                                                 ?
? Image URL: https://storage.blob.core.windows.net/original/     ?
?            tenant_1_20250624_143022_abc123_my_house.jpg?       ?
?            sv=2024-02-02&...                                   ?
?                                                                 ?
? Use the available OpenArt editing tools to complete this       ?
? request. Focus on making the requested edits while             ?
? maintaining image quality and realism.                         ?
? Return the URL of the edited image when complete.              ?
???????????????????????????????????????????????????????????????????

? Both system prompt AND user message sent together to Claude


STEP 5: Claude API Request Sent
?????????????????????????????????????????????????????????????????????????????
HTTP POST to: https://api.anthropic.com/v1/messages

Headers:
  ?? x-api-key: sk-ant-...
  ?? anthropic-version: 2023-06-01

Body (JSON):
{
  "model": "claude-opus-4-20250514",      ? From dataset or default
  "max_tokens": 1024,
  "system": "You are an image editing...",  ? System prompt
  "messages": [
    {
      "role": "user",
      "content": "Please edit this image...\n\nImage URL: https://..."  ? User message with URL
    }
  ]
}

Log: "Sending request to Claude API (model: claude-opus-4-20250514) 
       with image URL: https://storage.blob.core.windows.net/..."


STEP 6: Claude Processes (What Happens Inside Claude)
?????????????????????????????????????????????????????????????????????????????
Claude (Opus model):

1. Reads the system prompt
   ? Understands it will receive a URL-based approach
   ? Knows to look for "Image URL:" in the message
   ? Knows to fetch and edit using OpenArt MCP tools

2. Reads the user message
   ? Finds the edit instruction: "Change the roof color to red"
   ? Finds the Image URL in the message
   ? Parses the URL: https://storage.blob.core.windows.net/...

3. Fetches the image
   ? Makes HTTP request to Azure Blob URL
   ? Retrieves the full image (29 MB, no problem for URL approach)

4. Calls OpenArt MCP Tools
   ? Invokes the appropriate OpenArt editing tool
   ? Sends the instruction: "Change roof color to red"
   ? Applies the edits

5. Stores & Returns URL
   ? OpenArt returns the edited image URL
   ? Claude formats response: "Image successfully edited. 
       New URL: https://openart.com/..."


STEP 7: Claude Response Received
?????????????????????????????????????????????????????????????????????????????
HTTP Response from Claude:

{
  "id": "msg_...",
  "type": "message",
  "role": "assistant",
  "content": [
    {
      "type": "text",
      "text": "The roof color has been successfully changed to red. 
              Here's the URL to your edited image:
              https://openart.com/edited/abc123_red_roof.jpg"
    }
  ]
}

Log: "Claude response received: The roof color has been successfully 
       changed to red..."


STEP 8: URL Extraction & Response
?????????????????????????????????????????????????????????????????????????????
Code extracts the edited image URL:
  ? Regex finds: https://openart.com/edited/abc123_red_roof.jpg
  ? Validates it contains "image", "blob", "edited", or image extension

Returns to user:
{
  "success": true,
  "originalImageUrl": "https://storage.blob.core.windows.net/...",
  "editedImageUrl": "https://openart.com/edited/abc123_red_roof.jpg",
  "editTaskPerformed": "modify_color",
  "editTargetObject": "roof",
  "editDescription": "Image edited via Claude with OpenArt MCP: Change roof color to red",
  "metadata": {
    "api": "claude_with_openart_mcp",
    "model": "claude-opus-4-20250514",
    "imageUrl": "https://storage.blob.core.windows.net/..."
  },
  "processingTimeMs": 2341
}

? User gets both original and edited image URLs
```

---

## Key Points About URL Passing

### ? How the URL Gets to Claude

```
Your Code                          Claude's Perspective
???????????????????????????????????????????????????????????????????

imageUrl = "https://..."           System Prompt:
    ?                              "Look for Image URL: in messages"
userPrompt = $"...                     ?
  Image URL: {imageUrl}            Parses user message
    ?                                  ?
systemPrompt =                      Finds: "Image URL: https://..."
  "URL will be included..."             ?
    ?                              Extracts the URL
Both sent in                        Fetches image from URL
HTTP request                        Edits with OpenArt MCP
    ?                              Returns result URL
Claude receives both
```

### ? Why This Works Better Than Base64

| Aspect | Base64 Approach | URL Approach |
|--------|-----------------|-------------|
| **Data Size** | 29 MB ? 39 MB | 29 MB ? 200 bytes |
| **Network** | Huge request body | Tiny request, URL only |
| **Speed** | Slow upload | Fast upload |
| **Complexity** | Encode/decode overhead | Direct URL fetch |
| **Limits** | 10 MB API limit | No size limit on URLs |
| **Efficiency** | Wasteful | Optimal |

---

## Configuration in Practice

### Example 1: Default Model (No Dataset Config)

```csharp
// Dataset has no AIModel set
var dataset = new Dataset { AIModel = null };

// Code does this:
var modelName = !string.IsNullOrWhiteSpace(dataset.AIModel)
    ? dataset.AIModel                    // Skipped (null)
    : "claude-opus-4-20250514";          // ? This is used

// Result: Uses default Opus model
// Log: "Using AI model: claude-opus-4-20250514 (from dataset: NO (using default))"
```

### Example 2: Sonnet Model (Configured)

```csharp
// Dataset configured for faster, cheaper model
var dataset = new Dataset { AIModel = "claude-sonnet-4-20250514" };

// Code does this:
var modelName = !string.IsNullOrWhiteSpace(dataset.AIModel)
    ? dataset.AIModel                    // ? "claude-sonnet-4-20250514" is used
    : "claude-opus-4-20250514";          // Skipped

// Result: Uses Sonnet model
// Log: "Using AI model: claude-sonnet-4-20250514 (from dataset: YES)"
```

### Example 3: Haiku Model (Budget Option)

```csharp
// Dataset configured for fastest, cheapest model
var dataset = new Dataset { AIModel = "claude-haiku-4-5-20251001" };

// Code does this:
var modelName = !string.IsNullOrWhiteSpace(dataset.AIModel)
    ? dataset.AIModel                    // ? "claude-haiku-4-5-20251001" is used
    : "claude-opus-4-20250514";          // Skipped

// Result: Uses Haiku model (good for simple edits)
// Log: "Using AI model: claude-haiku-4-5-20251001 (from dataset: YES)"
```

---

## System Prompt vs User Message

### System Prompt (Sent Once, Stays Constant)

**Purpose**: Define Claude's role and behavior

```
"You are an image editing assistant..."
"IMPORTANT: The user will provide you with a URL..."
"Fetch the image from this URL..."
"Return the edited image URL..."
```

**In The Code**:
```csharp
var systemPrompt = "You are an image editing assistant..." +
                  "IMPORTANT: The user will provide you with a URL..." +
                  "Fetch the image from this URL...";

var requestPayload = new {
    system = systemPrompt,  // ? Sent here
    messages = new[] { ... }
};
```

### User Message (Specific to This Request)

**Purpose**: Provide specific instruction and data for THIS edit

```
"Please edit this image according to this instruction: Change roof color to red

Image URL: https://storage.blob.core.windows.net/...

Use the available OpenArt editing tools..."
```

**In The Code**:
```csharp
var userPrompt = $"Please edit this image according to this instruction: {editRequest.Instructions}\n\n" +
                $"Image URL: {editRequest.ImageUrl}\n\n" +
                "Use the available OpenArt editing tools...";

var requestPayload = new {
    messages = new[] {
        new { role = "user", content = userPrompt }  // ? Sent here
    }
};
```

---

## Logging Output You'll See

```
INFO: ImageEdit Agent editing image: my_house.jpg

INFO: Image format: image/jpeg, Size: 30528542 bytes

INFO: Uploading original image to blob storage...

INFO: Uploading blob: tenant_1_20250624_143022_abc123_my_house.jpg

INFO: Blob uploaded successfully with SAS URL

INFO: Original Image URL: https://storage.blob.core.windows.net/original/...

INFO: Parsed edit request - Task: modify_color, Target: roof

INFO: Using AI model: claude-opus-4-20250514 (from dataset: YES)

INFO: Sending request to Claude API (model: claude-opus-4-20250514) 
      with image URL: https://storage.blob.core.windows.net/original/...

INFO: Claude response received: The roof color has been successfully 
      changed to red. Here's the URL to your edited image...

INFO: Image editing completed in 2341ms
```

---

## Summary

? **URL Flow**: Image ? Azure Blob ? SAS URL ? In prompt text ? Claude receives ? Fetches ? Edits ? Returns new URL

? **Model Selection**: Check dataset.AIModel ? Use if set ? Otherwise use default

? **System Prompt**: Explains the URL approach so Claude knows what to expect

? **User Message**: Contains both the instruction AND the image URL

? **No Base64**: Just text and URLs, making it efficient and scalable

---

**Everything is connected and working as designed!** ?

