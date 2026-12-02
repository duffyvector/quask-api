# SIMPLIFIED TEXT EXTRACTION - Minimal Cleanup

## What Changed

### Extraction (ExtractTextContent)
- ? Removed: Checking for `<body>` tag specifically
- ? Now using: `doc.DocumentNode.InnerText` on the **whole document**
- ? Only removing: `<script>` and `<style>` tags
- ? Keeping: Everything else including nav, header, footer, meta

### Cleaning (CleanText)
- ? Removed: Email address filtering
- ? Removed: Phone number filtering
- ? Removed: Coordinate/number patterns
- ? Removed: JavaScript keyword filtering
- ? Kept: Only @context/@type pattern removal
- ? Kept: URL removal (they're not useful text)

## Why This Should Work

The previous extraction was **too selective**. By only removing `<script>` and `<style>` tags and using the full document's `InnerText`, we get **all visible text** regardless of how the HTML is structured.

## DO THIS NOW

### Step 1: Rebuild & Restart
```bash
dotnet clean
dotnet build
```

Then F5 to restart.

### Step 2: Delete Old Chunks
```sql
DELETE FROM KnowledgeChunks 
WHERE DatasetId = 'YOUR_DATASET_ID';
```

### Step 3: Re-Crawl
- Check "Clear existing chunks" ?
- Click "Crawl Website"

### Step 4: Check Debug Output
Look for logs like:
```
[ExtractTextContent] Full document InnerText length: 5432
[ExtractTextContent] After removing 3 scripts and 1 styles: 5100 chars
[CrawlPageAsync] URL: ... - Raw extracted text length: 5100
[CrawlPageAsync] URL: ... - After cleaning: 4800 chars
```

### Step 5: Verify Results
Expected:
- ? Most pages show text length > 1000 chars
- ? Multiple pages contributing chunks
- ? 100+ total chunks from 20+ pages

---

## Build Status
? **SUCCESS** - Ready to test

---

**If this still only produces 6 chunks from 1 page, it means the Clark website is EITHER:**
1. Using JavaScript rendering (content loaded by JavaScript, not in HTML)
2. Has unusual HTML structure
3. The 26 crawled pages are mostly redirects/duplicates

In that case, we'd need to use a **headless browser** (Selenium/Playwright) instead of just fetching HTML.
