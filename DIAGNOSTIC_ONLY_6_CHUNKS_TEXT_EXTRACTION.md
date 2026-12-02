# DIAGNOSTIC: Only 6 Chunks from 26 Pages - Text Extraction Issue

## The Problem

- ? Crawled: 26 pages
- ? Chunked: Only 6 chunks from 1 page
- ? Result: Most pages have empty or whitespace-only content

This means **text extraction is failing for 25 out of 26 pages**.

## Root Cause

The `ExtractTextContent()` method is likely removing **too much content** or the HTML structure doesn't have a `<body>` tag.

When we do:
```csharp
var bodyNode = doc.DocumentNode.SelectSingleNode("//body");
var textNode = bodyNode ?? doc.DocumentNode;
var text = textNode.InnerText;
```

If `<body>` is empty or doesn't exist, we get no text.

## Debugging Steps

### Step 1: Deploy & Run Fresh Crawl
1. Hot reload or restart app
2. Delete old chunks
3. Re-crawl website
4. Check logs

### Step 2: Look for These Logs
In the Debug Output window, search for:
```
[CrawlPageAsync] URL: https://...
[ExtractTextContent] Removed: X scripts, Y styles
```

You should see something like:
```
[ExtractTextContent] Removed: 3 scripts, 1 style, 2 meta. Extracted text length: 5432
[CrawlPageAsync] URL: https://example.com/page1 - Raw extracted text length: 5432
[CrawlPageAsync] URL: https://example.com/page1 - After cleaning: 432 chars
```

### Step 3: Identify Problem
Look for pages where:
```
[CrawlPageAsync] URL: https://example.com/page2 - Raw extracted text length: 0
[CrawlPageAsync] No usable text extracted from https://example.com/page2
```

This tells us the HTML has no extractable text.

---

## Likely Issues

### Issue 1: HTML Structure
The page might not have a proper `<body>` tag. Some sites use:
- `<div>` wrappers instead of body
- JavaScript-rendered content (no static HTML)
- Empty `<body>` with content loaded dynamically

### Issue 2: Over-Aggressive Tag Removal
Removing `<nav>` and `<footer>` might be removing content on some pages that structure their main content there.

### Issue 3: Content is in a Specific Container
Real content might be inside `<div class="content">` or `<article>` tags that we're not targeting.

---

## Quick Fix to Try

If most pages are showing `length: 0`, try this more inclusive approach:

```csharp
// Instead of just body, get text from ANY remaining nodes
var text = doc.DocumentNode.InnerText;  // Gets ALL text after removals
```

---

## Files Changed

`src/vectorapp.Application/Configuration/WebCrawlerService.cs`

**Added logging:**
- `ExtractTextContent()` - logs what was removed and text length
- `CrawlPageAsync()` - logs before/after text extraction

---

## DO THIS NOW

1. **Hot reload** the app (or restart)
2. **Delete old chunks**:
```sql
DELETE FROM KnowledgeChunks WHERE DatasetId = 'YOUR_DATASET_ID';
```

3. **Re-crawl** and watch the Debug Output
4. **Post the log lines** showing:
   - How many pages got zero-length text
   - Examples of URLs with zero text

This will tell us if it's a structural issue or a removal issue.

---

## Expected Output (Good)
```
[CrawlPageAsync] URL: https://www.clarkgravevault.com/about/why-use-a-clark - Raw extracted text length: 3421
[CrawlPageAsync] URL: https://www.clarkgravevault.com/about/why-use-a-clark - After cleaning: 1234 chars
[CrawlPageAsync] URL: https://www.clarkgravevault.com/our-vaults/what-is-a-vault - Raw extracted text length: 2891
[CrawlPageAsync] URL: https://www.clarkgravevault.com/our-vaults/what-is-a-vault - After cleaning: 987 chars
```

## Expected Output (Bad - The Problem)
```
[CrawlPageAsync] URL: https://www.clarkgravevault.com/about/why-use-a-clark - Raw extracted text length: 0
[CrawlPageAsync] No usable text extracted from https://www.clarkgravevault.com/about/why-use-a-clark
[CrawlPageAsync] URL: https://www.clarkgravevault.com/our-vaults/what-is-a-vault - Raw extracted text length: 0
[CrawlPageAsync] No usable text extracted from https://www.clarkgravevault.com/our-vaults/what-is-a-vault
```

If you're seeing the "Bad" output, the issue is in text extraction, not chunking.

---

**Run this and post the log output - that will show us exactly what's happening!**
