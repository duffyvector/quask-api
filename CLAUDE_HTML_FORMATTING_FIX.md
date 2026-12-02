# Claude HTML Formatting Fix

## Problem
Claude was outputting minified/concatenated CSS as text content in the HTML instead of properly formatted CSS in `<style>` tags.

**What we saw:**
```
<style>@page { margin-top: 80px; margin-bottom: 60px; } header { position: fixed; top: -60px; }
```

**What we needed:**
```html
<!DOCTYPE html>
<html>
<head>
  <style>
    @page {
      margin-top: 80px;
      margin-bottom: 60px;
    }
    header {
      position: fixed;
      top: -60px;
    }
  </style>
</head>
<body>
  <!-- Report content -->
</body>
</html>
```

## Root Cause
The prompt instructions were not clear enough about:
1. The exact HTML structure Claude should output
2. That CSS should NOT be minified
3. That the style tag should be in the `<head>` section
4. The complete document structure required

## Solution Applied
Updated `GenerateHtmlReportAsync` method in `ReportAgentExecutor.cs` to:

### 1. Better Header/Footer Instructions
```csharp
headerFooterPrompt = @"IMPORTANT: Include a <style> tag in the <head> with CSS @page rules for headers and footers.

Your HTML MUST have this structure in the <head> section:
<head>
  <title>Report</title>
  <style>
    @page {
      size: A4 portrait;
      margin-top: 1.5in;
      ...
    }
  </style>
</head>";
```

### 2. Explicit HTML Document Structure
```csharp
var fullPrompt = $@"...

GENERATE A COMPLETE HTML DOCUMENT:

You MUST output a complete, valid HTML document with this structure:
1. <!DOCTYPE html> at the start
2. <html> opening tag
3. <head> section with <title> and <style> tags
4. <body> section with report content
5. </html> closing tag";
```

### 3. Critical CSS Formatting Instructions
```csharp
- Output ONLY valid HTML - no markdown, no code blocks, no explanations
- Start with <!DOCTYPE html> and end with </html>
- Keep all CSS properly formatted (not minified) in the <style> tag
- Include ALL CSS styling in a <style> tag in the <head> (not inline, not external)
```

## Key Changes

| Aspect | Before | After |
|--------|--------|-------|
| HTML Structure | Implied | Explicitly defined with example |
| CSS Formatting | Not specified | Explicitly: "Keep all CSS properly formatted (not minified)" |
| Style Location | Generic mention | Specific: "<style> tag in the <head>" |
| Document Flow | Generic description | Step-by-step structure (DOCTYPE, html, head, body, close) |

## How It Works Now

1. **Prompt is Clear**: Claude understands it must output a complete, valid HTML document
2. **CSS is Formatted**: Claude outputs CSS with proper line breaks and indentation
3. **Headers/Footers**: CSS @page rules for headers/footers are in the `<style>` section
4. **No Minification**: CSS is human-readable and proper for PDF rendering

## Testing

After applying this fix, test with:
1. Generate a report with headers and footers
2. Verify the HTML output contains proper `<style>` tags
3. Check that CSS is formatted (not minified)
4. Confirm headers/footers appear in the PDF without overlap

## Files Modified
- `src\vectorapp.Application\Configuration\Agents\ReportAgentExecutor.cs`
  - `GenerateHtmlReportAsync()` method
  - Updated header/footer prompt generation
  - Improved full prompt instructions
