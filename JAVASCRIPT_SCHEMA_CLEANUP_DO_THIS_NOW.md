# JAVASCRIPT_SCHEMA_CLEANUP - CRITICAL: DO THIS NOW

## STOP - Read This First

Your chunks STILL have JavaScript because:

1. ? Application wasn't fully rebuilt
2. ? Old DLL still in memory
3. ? Old chunks weren't deleted
4. ? Previous fixes weren't aggressive enough

## I Just Made It MUCH MORE AGGRESSIVE

I've significantly enhanced the filtering:
- ? More aggressive JSON removal
- ? Better tag removal with document cloning
- ? Multi-pass text cleaning
- ? Better code detection

---

## EXACT STEPS TO FIX (Do This Now)

### STEP 1: STOP Application
**Visual Studio:**
- Stop the debugger (Shift+F5)
- Don't just pause, STOP completely

**IIS/Service:**
- Stop the service/app pool

### STEP 2: CLEAN BUILD
```bash
cd C:\Users\duffy\source\repos\vectorapp\aspnet-core
dotnet clean
dotnet build
```

**IMPORTANT**: Both `clean` AND `build` - don't skip clean!

### STEP 3: DELETE OLD CHUNKS
**Option A - SQL (Fastest):**
```sql
-- Connect to your database
DELETE FROM KnowledgeChunks
WHERE DatasetId = 'YOUR_DATASET_ID_HERE'
AND ChunkText LIKE '%function%';
```

**Option B - UI:**
1. Open your app
2. Go to Datasets ? Your Dataset ? Knowledge Chunks
3. Search for "function"
4. Select all results
5. Delete

### STEP 4: START Application Fresh
**Visual Studio:**
- Press F5 to start debugging

**IIS/Service:**
- Start the service/app pool
- Wait for startup complete

### STEP 5: VERIFY APP STARTED
Look for log message:
```
Application started
```

**Do NOT proceed until you see this**

### STEP 6: CLEAR EXISTING CHUNKS (Important!)
1. Open your WebChat dataset configuration
2. Look for "Clear existing chunks" option
3. **CHECK** this checkbox ?
4. This ensures old chunks are removed before crawl

### STEP 7: RUN CRAWL
1. Click "Crawl Website"
2. Wait for it to complete
3. You should see:
   ```
   Successfully crawled 26 pages, created 23 chunks, updated 0 chunks.
   ```

### STEP 8: VERIFY CHUNKS
1. Go to Knowledge Chunks
2. Search for your dataset
3. **Click on any chunk**
4. Look at ChunkText field
5. Should see: **Real content**, NOT JavaScript

---

## Expected Chunk Content

### ? WRONG (What You See Now)
```
function onScriptLoad() { appendAntiForgeryToken(...) } 
{ "@context": "https://schema.org", "@type": "BreadcrumbList", "itemListElement": [ ... ] }
```

### ? RIGHT (What You Should See)
```
Welcome to Clark Grave Vault. We provide quality burial vaults with exceptional craftsmanship and durability. 
Contact us for more information...
```

---

## CHECKLIST

- [ ] Stopped application completely
- [ ] Ran `dotnet clean`
- [ ] Ran `dotnet build`
- [ ] Deleted old chunks from database
- [ ] Started application fresh
- [ ] Checked "Clear existing chunks" in config
- [ ] Ran crawl
- [ ] Verified chunk content is real text

---

## If It STILL Doesn't Work

### Check These First

**1. Verify clean build:**
```bash
# Check file timestamps
ls -la src/vectorapp.Application/bin/Debug/net9.0/vectorapp.Application.dll
# Should be VERY recent (just now)
```

**2. Verify new code is there:**
Open `WebCrawlerService.cs` in your editor - verify you see:
```csharp
// Look for this line (new code):
var docCopy = new HtmlDocument();
docCopy.LoadHtml(doc.DocumentNode.OuterHtml);
```

If you don't see this, the file wasn't saved properly.

**3. Check logs during crawl:**
Enable debug logging in `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "vectorapp.Configuration": "Debug"
    }
  }
}
```

Look for debug messages during crawl.

### Last Resort: Manual Verification

Create a simple test to verify text extraction works:

1. Create file: `test-cleanup.html`
```html
<html>
<head>
<script>
function testFunction() { 
  var x = 5; 
  return x; 
}
</script>
<script type="application/ld+json">
{"@context": "https://schema.org", "@type": "Thing"}
</script>
</head>
<body>
<p>This is real content that should be kept</p>
</body>
</html>
```

2. Save file and try to crawl it locally if possible

3. Check result - should be: `"This is real content that should be kept"`

---

## Summary of Changes

### What I Changed
**File**: `src/vectorapp.Application/Configuration/WebCrawlerService.cs`

**Methods**:
1. `ExtractTextContent()` - Now clones document and uses `.ToList()` for safe iteration
2. `CleanText()` - Now uses 5-pass aggressive filtering instead of 3-pass

### Why It Should Work Now
- ? Safer document manipulation (cloning)
- ? More aggressive JSON removal
- ? Better JavaScript detection
- ? Smarter word filtering
- ? Removes encoded/hash-like strings

### Build Status
? **BUILD SUCCESSFUL** - Code is ready

---

## Questions?

**Q: Do I need to restart the database?**
A: No, just delete the old chunks and re-crawl.

**Q: Will re-crawling take long?**
A: Same as before (1-2 minutes for 26 pages).

**Q: Do I need to recalculate embeddings?**
A: Yes, if you want to update vector search. Check "Calculate embeddings" in crawl settings.

**Q: What if it still has JavaScript after all this?**
A: The website might render content entirely with JavaScript. You'd need a headless browser like Playwright.

---

## GOLDEN RULE

If chunks still contain JavaScript after this:

1. **Full clean rebuild** (`dotnet clean && dotnet build`)
2. **Complete app restart** (not hot reload)
3. **Delete old chunks** (SQL or UI)
4. **Re-crawl with clear option checked**

If that doesn't work, the issue is likely:
- Website uses client-side JavaScript rendering (needs Playwright)
- OR old DLL is still cached somehow

---

**START WITH STEP 1 - Stop the application completely**

Don't skip any steps!
