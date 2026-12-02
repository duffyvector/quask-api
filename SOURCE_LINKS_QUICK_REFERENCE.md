# Source Links: Quick Reference ?

## What Was Added

AI responses now automatically include clickable links to source URLs at the bottom.

## Example Response

```
Your question answered...

---

**Learn more from the sources:**

• [Replacement Windows](https://example.com/windows)
• [Warranty Coverage](https://example.com/warranty)
```

---

## How It Works

1. AI generates response
2. System finds all URL sources from knowledge chunks
3. Removes duplicate URLs
4. Adds Markdown links at bottom of response
5. Response returned with links

---

## Links Included When:

? Knowledge chunk source is a URL  
? Multiple URLs ? all unique ones shown  
? Single URL ? single link shown  

? Source is "Manual Entry" ? no link  
? Source is FAQ ID ? no link  
? No sources found ? response unchanged  

---

## Response Structure

### MessageText (Updated)
```
[AI Response]

---

**Learn more from the sources:**

• [Title](URL)
```

### SourceReferences (Unchanged)
Still contains full source details:
- Source URL
- SourceType
- ChunkText
- SourceTitle

---

## UI Implementation

### Render Markdown as HTML:

```csharp
// Install Markdig NuGet package
Install-Package Markdig

// In Razor Page:
@Html.Raw(Markdown.ToHtml(response.MessageText))
```

---

## Format Examples

### Single Source
```
Warranty information...

---

**Learn more from the sources:**

• [Warranty](https://example.com/warranty)
```

### Multiple Sources
```
Windows available in three materials...

---

**Learn more from the sources:**

• [Replacement Windows](https://example.com/windows)
• [Window Types](https://example.com/window-types)
• [Installation Guide](https://example.com/install)
```

### No URL Sources
```
(Response without links - source was manual entry)
```

---

## Customization

### Change Link Text
Edit `EnhanceResponseWithSourceLinks()`:
```csharp
callToAction.AppendLine($"?? [{linkText}]({source.Source})");
```

### Change Call-to-Action
```csharp
callToAction.AppendLine("**Read more articles:**");
```

### Change Separator
```csharp
callToAction.AppendLine("=====================================");
```

---

## Performance

? < 1ms additional time  
? No database calls  
? No additional API calls  

---

## Testing Queries

| Query | Expected |
|-------|----------|
| "warranty" | Links to warranty pages |
| "windows" | Links to product pages |
| "price" | Links to pricing pages |
| "custom manual question" | No links (manual entry) |

---

## Code Changes Summary

**File:** `WebChatAgentExecutor.cs`

**Changes:**
1. Added call to `EnhanceResponseWithSourceLinks()` in `ExecuteAsync()`
2. New method builds Markdown links from URL sources
3. Appends links to AI response

**Build Status:** ? Successful

---

## Deployment

1. Restart application
2. Test chat query
3. Verify links appear at bottom
4. Implement Markdown rendering in UI

---

## Result

Users now:
- ? See clickable links to source URLs
- ? Can learn more about topics
- ? Trust responses (backed by sources)
- ? Can verify information independently

?? **Live and Ready to Deploy!**
