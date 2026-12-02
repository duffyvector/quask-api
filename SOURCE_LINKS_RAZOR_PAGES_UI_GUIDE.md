# Rendering Source Links in Razor Pages UI

## Quick Start: Display Links

Your WebChat response now includes Markdown-formatted links. Here's how to display them in Razor Pages.

---

## Option 1: Using Markdig (Recommended)

### Step 1: Install Markdig
```
Install-Package Markdig
```

### Step 2: In Your Razor Page

```html
@using Markdig

@{
    var response = Model.ChatResponse;
}

<div class="ai-message">
    <!-- Render MessageText as HTML (converts Markdown to HTML) -->
    @Html.Raw(Markdown.ToHtml(response.MessageText))
</div>
```

### Result:
Links automatically render as clickable `<a>` tags!

---

## Option 2: HTML Helper Extension (Custom)

### Create Extension:

```csharp
// In vectorapp.Web.Core/Extensions/MarkdownExtensions.cs

using Markdig;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Encodings.Web;

namespace vectorapp.Web.Core.Extensions;

public static class MarkdownExtensions
{
    public static IHtmlContent RenderAsMarkdown(this IHtmlHelper html, string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
            return HtmlString.Empty;

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var html_content = Markdown.ToHtml(markdown, pipeline);
        return new HtmlString(html_content);
    }
}
```

### Use in Razor Page:

```html
@Html.RenderAsMarkdown(response.MessageText)
```

---

## Option 3: Display Both Response + Source References

### Complete Component Example:

```html
@using vectorapp.Configuration.Dtos

@{
    var response = Model.ChatResponse;
}

<div class="chat-container">
    <!-- AI Response with Markdown Links -->
    <div class="ai-response">
        <div class="message-content">
            @Html.Raw(Markdown.ToHtml(response.MessageText))
        </div>
    </div>

    <!-- Source References Panel (Below Response) -->
    @if (response.SourceReferences?.Count > 0)
    {
        <div class="source-references-panel">
            <div class="sources-header">
                <h4>?? Knowledge Base Sources</h4>
                <span class="source-count">(@response.SourceReferences.Count sources)</span>
            </div>

            <div class="sources-list">
                @foreach (var reference in response.SourceReferences)
                {
                    <div class="source-item">
                        <div class="source-header">
                            <strong>@reference.SourceTitle</strong>
                            <span class="source-type">@reference.SourceType</span>
                        </div>

                        <p class="source-text">
                            @reference.ChunkText
                        </p>

                        @if (reference.Source.StartsWith("http"))
                        {
                            <a href="@reference.Source" 
                               target="_blank" 
                               class="source-link">
                                ?? Visit Source
                            </a>
                        }
                    </div>
                }
            </div>
        </div>
    }
</div>

<style>
    .chat-container {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
    }

    .ai-response .message-content {
        padding: 1rem;
        background: #f9f9f9;
        border-radius: 8px;
        line-height: 1.6;
    }

    .ai-response a {
        color: #0066cc;
        text-decoration: none;
    }

    .ai-response a:hover {
        text-decoration: underline;
    }

    .source-references-panel {
        border-top: 2px solid #e0e0e0;
        padding-top: 1rem;
    }

    .sources-header {
        display: flex;
        justify-content: space-between;
        align-items: center;
        margin-bottom: 1rem;
    }

    .source-count {
        color: #999;
        font-size: 0.9rem;
    }

    .sources-list {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
    }

    .source-item {
        padding: 0.75rem;
        border: 1px solid #e0e0e0;
        border-radius: 6px;
        background: #fafafa;
    }

    .source-header {
        display: flex;
        justify-content: space-between;
        margin-bottom: 0.5rem;
    }

    .source-type {
        font-size: 0.8rem;
        color: #666;
        background: #e0e0e0;
        padding: 0.25rem 0.5rem;
        border-radius: 3px;
    }

    .source-text {
        font-size: 0.9rem;
        color: #555;
        margin: 0.5rem 0;
        line-height: 1.4;
    }

    .source-link {
        display: inline-block;
        margin-top: 0.5rem;
        color: #0066cc;
        text-decoration: none;
        font-size: 0.9rem;
    }

    .source-link:hover {
        text-decoration: underline;
    }
</style>
```

---

## Option 4: Collapsible Sources Panel

### Show/Hide Source Details:

```html
@{
    var showSources = false;  // Toggle with button
}

<!-- Toggle Button -->
<button onclick="toggleSources()" class="toggle-button">
    @if (showSources) { Hide Sources } else { Show Sources }
</button>

<!-- Sources Panel (Initially Hidden) -->
<div id="sources-panel" style="display: @(showSources ? "block" : "none");">
    @foreach (var reference in response.SourceReferences)
    {
        <div class="source-item">
            <strong>@reference.SourceTitle</strong>
            <p>@reference.ChunkText</p>
            @if (reference.Source.StartsWith("http"))
            {
                <a href="@reference.Source" target="_blank">
                    Visit Source
                </a>
            }
        </div>
    }
</div>

<script>
    function toggleSources() {
        var panel = document.getElementById('sources-panel');
        panel.style.display = panel.style.display === 'none' ? 'block' : 'none';
    }
</script>
```

---

## Response MessageText Format

The `MessageText` now contains:

```
[AI Generated Response about the topic...]

---

**Learn more from the sources:**

• [Source Title 1](https://example.com/page1)
• [Source Title 2](https://example.com/page2)
```

When converted to HTML by Markdig:

```html
<p>[AI Generated Response about the topic...]</p>

<hr>

<p><strong>Learn more from the sources:</strong></p>

<ul>
  <li><a href="https://example.com/page1">Source Title 1</a></li>
  <li><a href="https://example.com/page2">Source Title 2</a></li>
</ul>
```

---

## CSS Styling Tips

### Make Links Stand Out:

```css
/* Response Links */
.message-content a {
    color: #0066cc;
    font-weight: 500;
    text-decoration: underline;
    transition: color 0.2s;
}

.message-content a:hover {
    color: #0052a3;
}

/* Source References */
.source-item a {
    display: inline-block;
    padding: 0.5rem 1rem;
    background: #e3f2fd;
    border-radius: 4px;
    color: #0066cc;
    text-decoration: none;
    margin-top: 0.5rem;
}

.source-item a:hover {
    background: #bbdefb;
}
```

---

## Complete Page Implementation

### Create a new component or partial view:

**File: `_ChatMessageComponent.cshtml`**

```html
@using Markdig
@using vectorapp.Configuration.Dtos

@model WebChatAgentResponseDto

@if (Model == null)
{
    return;
}

<div class="chat-message @(Model.Success ? "success" : "error")">
    @if (Model.Success)
    {
        <!-- AI Response (with Markdown rendering) -->
        <div class="message-body">
            @Html.Raw(Markdown.ToHtml(Model.MessageText))
        </div>

        <!-- Source References (if available) -->
        @if (Model.SourceReferences?.Count > 0)
        {
            <div class="message-sources">
                <details class="sources-details">
                    <summary class="sources-summary">
                        ?? Sources (Click to expand)
                    </summary>
                    
                    <div class="sources-content">
                        @foreach (var source in Model.SourceReferences)
                        {
                            <div class="source-item">
                                <h5>@source.SourceTitle</h5>
                                <p>@source.ChunkText</p>
                                @if (!string.IsNullOrEmpty(source.Source) && source.Source.StartsWith("http"))
                                {
                                    <a href="@source.Source" target="_blank">
                                        View Full Page ?
                                    </a>
                                }
                            </div>
                        }
                    </div>
                </details>
            </div>
        }
    }
    else
    {
        <div class="error-message">
            <strong>Error:</strong> @Model.ErrorMessage
        </div>
    }
</div>

<style>
    .chat-message {
        margin: 1rem 0;
        padding: 1rem;
        border-radius: 8px;
        background: #f5f5f5;
    }

    .message-body {
        line-height: 1.6;
    }

    .message-body p {
        margin: 0.5rem 0;
    }

    .message-body a {
        color: #0066cc;
        text-decoration: underline;
    }

    .message-sources {
        margin-top: 1rem;
        border-top: 1px solid #ddd;
        padding-top: 1rem;
    }

    .sources-summary {
        cursor: pointer;
        font-weight: bold;
        color: #333;
    }

    .sources-content {
        margin-top: 0.5rem;
    }

    .source-item {
        padding: 0.75rem;
        margin: 0.5rem 0;
        background: white;
        border-left: 3px solid #0066cc;
    }

    .source-item h5 {
        margin: 0 0 0.5rem 0;
        font-size: 0.95rem;
    }

    .source-item p {
        margin: 0.5rem 0;
        font-size: 0.9rem;
        color: #666;
    }

    .source-item a {
        display: inline-block;
        margin-top: 0.5rem;
        padding: 0.4rem 0.8rem;
        background: #e3f2fd;
        color: #0066cc;
        text-decoration: none;
        border-radius: 4px;
        font-size: 0.85rem;
    }
</style>
```

### Use in your page:

```html
@await Html.PartialAsync("_ChatMessageComponent", chatResponse)
```

---

## Best Practices

1. ? **Always render as Markdown** - Use Markdig or equivalent
2. ? **Open links in new tab** - Add `target="_blank"` and `rel="noopener noreferrer"`
3. ? **Show source references** - Display both inline links and detailed panel
4. ? **Mobile responsive** - Test on mobile devices
5. ? **Test links** - Verify they're clickable and lead to right pages

---

## Summary

| Approach | Effort | Result |
|----------|--------|--------|
| Markdig + Html.Raw | Easy | ? Links render |
| Custom Extension | Medium | ? Cleaner code |
| Full Component | Moderate | ? Complete display |
| Collapsible | Moderate | ? Better UX |

**Recommendation:** Start with **Option 1 (Markdig)** for quick implementation! ??
