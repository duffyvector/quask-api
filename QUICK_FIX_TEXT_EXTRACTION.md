# QUICK FIX - Only Removing Necessary Tags Now

## What Was Wrong
Removing `<nav>`, `<footer>`, `<header>` tags was stripping out **real content**, leaving most pages empty.

## What's Fixed
**Only remove tags with NO content:**
- ? `<script>` - JavaScript/JSON-LD
- ? `<style>` - CSS
- ? `<meta>` - Metadata
- ? `<noscript>` - Fallback content

**Keep everything else:**
- ? `<nav>` - Often has real text
- ? `<header>` - Often has real text
- ? `<footer>` - Often has real text

## DO THIS NOW

1. **Restart app** (F5)
2. **Delete chunks**:
```sql
DELETE FROM KnowledgeChunks WHERE DatasetId = 'YOUR_DATASET_ID';
```

3. **Re-crawl** - Check "Clear existing chunks" ?
4. **Verify** - Should now have chunks from all 26 pages

---

**Build Status**: ? SUCCESS

**Expected**: Instead of 6 chunks from 1 page ? 100+ chunks from 20+ pages
