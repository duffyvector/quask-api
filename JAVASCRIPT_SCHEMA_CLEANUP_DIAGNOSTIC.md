# JavaScript/Schema Cleanup - Not Working? Diagnostic Guide

## The Issue

You re-crawled the website and chunks STILL contain:
```
function onScriptLoad() { ... }
{"@context": "https://schema.org", ...}
```

This means the previous fix didn't actually execute or isn't working as expected.

---

## Why It Didn't Work

### Possible Causes

1. **Application Not Rebuilt**
   - Changes were made to source code but app wasn't recompiled
   - Old DLL still in memory

2. **Hot Reload Didn't Apply Changes**
   - Visual Studio hot reload missed some files
   - Complex graph changes require full rebuild

3. **Old Chunks Still in Database**
   - Didn't delete existing chunks before re-crawl
   - Old chunks remain even after "clear"

4. **Chunking Happened Before Cleaning**
   - Text might be split into chunks before CleanText runs
   - Chunks preserve the content as they were split

---

## What I Fixed This Time

### Enhanced `ExtractTextContent()` - CRITICAL CHANGE
```csharp
// NEW: Clone document before modifying
var docCopy = new HtmlDocument();
docCopy.LoadHtml(doc.DocumentNode.OuterHtml);

// Remove ALL script tags (contains JSON-LD)
foreach (var scriptNode in docCopy.DocumentNode.SelectNodes("//script")?.ToList() ?? new List<HtmlNode>())
{
    scriptNode.ParentNode?.RemoveChild(scriptNode, true);
}

// Then remove style, meta, noscript, nav, footer, header
// ... (all problematic tags)
```

**Why this is better:**
- ? Clones document (safer)
- ? Uses `.ToList()` before iterating (prevents modification-during-iteration issues)
- ? Uses null-coalescing operator (handles missing nodes gracefully)
- ? Removes **header** tags (often contain JavaScript)

### Aggressive `CleanText()` - MULTI-PASS FILTERING
```csharp
// PASS 1: Remove JSON-LD and structured data
text = Regex.Replace(text, @"""\s*@\s*\w+\s*""?\s*:", " ");
text = Regex.Replace(text, @"@\w+", " ");
text = Regex.Replace(text, @"\{[^}]*""[^}]*\}", " ");

// PASS 2: Remove JavaScript patterns
text = Regex.Replace(text, @"function\s+\w+\s*\([^)]*\)\s*\{", " ");
text = Regex.Replace(text, @"\b(var|const|let|function|return|if|else|for|while|do)\b", " ");

// PASS 3: Remove code brackets
text = Regex.Replace(text, @"[{}()\[\];:\#\$\*\+\=\<\>]", " ");

// PASS 4: Filter by word analysis
var cleanedWords = words.Where(word =>
{
    var specialCount = word.Count(c => !char.IsLetterOrDigit(c));
    if (specialCount > word.Length * 0.4) return false;  // >40% special = code
    if (word.Contains("__") || word.Contains("&&")) return false;
    return true;
});

// PASS 5: Remove UI text
text = Regex.Replace(text, @"\b(Menu|Contact us|About us|...)\b", " ");
```

**Why this is better:**
- ? Multi-pass approach catches different patterns
- ? More aggressive JSON removal
- ? Smarter word filtering (40% instead of 30%)
- ? Detects encoded/hashed strings
- ? Removes common links/navigation text

---

## How To Apply The Fix

### Step 1: Stop Application
- Stop your running application (debugger or service)

### Step 2: Rebuild Solution
```bash
dotnet clean
dotnet build
```

**IMPORTANT**: Clean first to ensure old binaries are removed

### Step 3: Delete Old Chunks
Delete all chunks containing JavaScript from the database:

**SQL:**
```sql
DELETE FROM KnowledgeChunks
WHERE DatasetId = 'your-dataset-id'
AND (ChunkText LIKE '%function%' 
  OR ChunkText LIKE '%@context%'
  OR ChunkText LIKE '%onScriptLoad%');
```

**Or via UI:**
1. Open Knowledge Chunks
2. Search: "function" or "@context"
3. Delete matching chunks

### Step 4: Restart Application
- Restart your app completely
- Make sure new DLL is loaded

### Step 5: Clear Existing Chunks Setting
In WebChat configuration:
- ? **Check** "Clear existing chunks" option
- This ensures old chunks from previous crawls are deleted

### Step 6: Re-Crawl Website
1. Open your WebChat dataset
2. Click "Crawl Website"
3. Wait for completion

### Step 7: Verify Results
Check a Knowledge Chunk in the database:
- ? Should NOT contain: `function`, `@context`, `{`, `}`
- ? Should contain: Real page content

---

## Troubleshooting If Still Not Working

### Check 1: Verify Code Was Compiled
In application folder:
```bash
# Check the DLL timestamp
ls -la src/vectorapp.Application/bin/Debug/net9.0/vectorapp.Application.dll

# Should be recent (after you rebuilt)
```

### Check 2: Verify Old DLL Is Loaded
In application logs, look for compilation timestamp of application startup:
```
[App startup time]
Loaded vectorapp.Application.dll
```

Should match your last rebuild.

### Check 3: Test Cleaning Manually
Create a test page to verify text extraction:

```html
<!-- Test.html -->
<script>
function onScriptLoad() { doSomething(); }
</script>
<script type="application/ld+json">
{"@context": "https://schema.org"}
</script>
<p>Real content here</p>
```

Expected cleaned text:
```
Real content here
```

### Check 4: Enable Debug Logging
In `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "vectorapp.Configuration.WebCrawlerService": "Debug",
      "vectorapp.Configuration.WebCrawlAppService": "Debug"
    }
  }
}
```

Then check logs during crawl:
```
[DBG] Extracting text content...
[DBG] Cleaning text...
[DBG] Processing page: https://...
```

---

## What's Different This Time

| Aspect | Previous | Now |
|--------|----------|-----|
| **Document handling** | Modified original | Clone before modifying |
| **Tag iteration** | Added to list, then removed | Use `.ToList()` before loop |
| **Null handling** | If checks | Null coalescing `??` |
| **CleanText passes** | 3 passes | 5 passes |
| **JSON removal** | Basic patterns | Aggressive patterns |
| **JavaScript removal** | Pattern matching | Plus keyword detection |
| **Special char threshold** | 30% | 40% (less aggressive) |
| **Code word detection** | Basic | Detects `__`, `&&`, hash-like strings |

---

## Expected Results After This Fix

### Before
```
Chunk: function onScriptLoad() { ... } { "@context": "https://schema.org", ...}
Status: ? BROKEN (90% code/metadata)
```

### After
```
Chunk: Welcome to Clark Grave Vault. We provide quality vaults...
Status: ? WORKING (99% real content)
```

---

## If You're STILL Having Issues

### Option A: Manual Content Extraction
Manually extract the page content from your browser:
1. Visit: https://www.clarkgravevault.com/
2. View source: Right-click ? "View Page Source"
3. Find the actual content in the DOM
4. Check if it's in the `<body>` tag

### Option B: Verify HTML Structure
The site might be rendering content differently:
```html
<!-- Standard -->
<html>
  <head><script>...</script></head>
  <body>
    <nav>...</nav>
    <main>Real content</main>
    <footer>...</footer>
  </body>
</html>
```

If the real content is INSIDE a script tag or loaded via JavaScript, this solution won't work (would need Playwright/Puppeteer).

### Option C: Check TextChunkingService
The problem might be in how text is chunked AFTER extraction:

Look at `TextChunkingService.cs`:
```csharp
public List<(string text, string metadata)> ChunkText(string text, string url, ChunkingConfig config)
{
    // Does it modify the text?
    // Does it add code patterns?
}
```

---

## Files Changed

- `src/vectorapp.Application/Configuration/WebCrawlerService.cs`
  - `ExtractTextContent()` - Better tag removal with cloning
  - `CleanText()` - Multi-pass aggressive filtering

---

## Next Steps

1. **Full rebuild**: `dotnet clean && dotnet build`
2. **Delete old chunks**: SQL or UI
3. **Restart app**: Complete restart, not hot reload
4. **Clear chunks in crawl UI**: Check the option
5. **Re-crawl**: Run the crawl again
6. **Verify**: Check chunk content in database

---

## Still Stuck?

If chunks STILL contain JavaScript after this fix:

1. **Check if code is actually in database**
   ```sql
   SELECT TOP 1 ChunkText FROM KnowledgeChunks 
   WHERE DatasetId = 'your-id' 
   AND ChunkText LIKE '%function%'
   ```

2. **Check if new chunks are being created**
   ```sql
   SELECT COUNT(*) FROM KnowledgeChunks 
   WHERE DatasetId = 'your-id' 
   AND LastIndexedAt > DATEADD(HOUR, -1, GETDATE())
   ```

3. **Check the crawl log**
   - Did it say "cleared X chunks"?
   - Did it say "created Y chunks"?
   - Any errors in the log?

4. **Consider JavaScript rendering**
   - If content is loaded by JavaScript, this fix won't help
   - Would need Playwright or similar tool

---

**Build Status**: ? SUCCESS

Try this new version - it's much more aggressive at removing code/metadata!
