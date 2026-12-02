# JavaScript & Schema Extraction - Quick Fix

## Your Issue

Chunks contain:
```
function onScriptLoad() { ... }
{"@context": "https://schema.org", "@type": "BreadcrumbList", ...}
```

Instead of page content.

---

## Root Cause

Website has:
- ? JavaScript code in HTML
- ? JSON-LD schema markup
- ? Old code didn't remove these properly

---

## What I Fixed

### Enhanced Extraction
```csharp
// BEFORE: Only removed <script>, <style>, <nav>, <footer>
// AFTER: Also removes <meta>, <noscript>, plus extra filtering
```

### Advanced Cleaning
```csharp
// BEFORE: Just removed extra whitespace
// AFTER: Filters JSON patterns, JavaScript code, metadata
```

---

## Expected Improvement

**Before:**
```
"function onScriptLoad() { ... } { "@context": "https://schema.org", ...}"
```

**After:**
```
"Clark Grave Vault provides quality burial vaults with warranty..."
```

---

## What To Do

### Step 1: Rebuild
```bash
dotnet build
```

### Step 2: Clear Old Chunks (Optional)
Delete chunks with JavaScript:
```sql
DELETE FROM KnowledgeChunks
WHERE ChunkText LIKE '%function%' OR ChunkText LIKE '%"@context%';
```

### Step 3: Re-Crawl
- Check "Clear existing chunks"
- Click "Crawl Website"

### Step 4: Verify
Check chunks - should show real content, not code.

---

## Removed

? `<script>` tags and JSON-LD
? `<style>` tags
? `<meta>` tags
? `<noscript>` elements
? Code patterns and special chars
? Metadata URLs

---

## Build Status

? SUCCESS - Ready to use!

---

## Files Changed
- `src/vectorapp.Application/Configuration/WebCrawlerService.cs`

---

**Try it now - chunks should contain real content!**
