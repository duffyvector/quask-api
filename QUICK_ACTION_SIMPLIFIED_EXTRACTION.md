# QUICK ACTION - Simplified Extraction

## What's Different Now

**Old approach:** Complex filtering, checking body tag, removing meta/noscript
**New approach:** Dead simple - get all text, remove only script/style, minimal cleanup

## Why

If we're still only getting 6 chunks from 1 page, the issue is **not** aggressive filtering. It's that the extraction itself is fundamentally broken. 

The fix: **Stop overthinking it**. Just get all visible text using `doc.DocumentNode.InnerText` (the simplest possible way).

## DO THIS NOW

1. **Rebuild**: `dotnet clean && dotnet build`
2. **Restart**: F5
3. **Delete chunks**:
```sql
DELETE FROM KnowledgeChunks WHERE DatasetId = 'YOUR_DATASET_ID';
```

4. **Re-crawl** with "Clear existing chunks" ?

5. **Watch Debug Output** for extraction lengths

---

## If This STILL Doesn't Work

If you still only get 6 chunks, the Clark website is probably using **JavaScript rendering** - content is loaded by JavaScript AFTER the HTML is downloaded, so our static HTML fetch doesn't see it.

Solution: Would need **Selenium/Playwright** (headless browser) instead of just HttpClient.

---

**Build Status**: ? SUCCESS
