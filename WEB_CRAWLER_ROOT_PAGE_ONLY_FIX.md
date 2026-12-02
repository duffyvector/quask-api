# Web Crawler - Only Getting Root Page FIX Guide

## Quick Diagnosis

Your crawler is only returning the root page because **one of these 4 reasons**:

1. ? **robots.txt is blocking the crawler** (MOST LIKELY)
2. ? **Sitemap fetching not implemented** (JUST FIXED)
3. ? **Links aren't being found in HTML** (website uses JavaScript)
4. ? **Host filter is rejecting subpages**

---

## Solution A: Fix robots.txt Issue (Try This First!)

### What's Happening

By default, the crawler respects `robots.txt`:

```csharp
public bool RespectRobotsTxt { get; set; } = true;
```

If `https://www.clarkgravevault.com/robots.txt` blocks bots, crawling stops at the root page.

### Fix: Disable robots.txt Checking

In your UI, when configuring the WebChat dataset, set:

```json
{
  "web": {
    "baseUrl": "https://www.clarkgravevault.com/",
    "allowedHosts": ["clarkgravevault.com", "www.clarkgravevault.com"],
    "respectRobotsTxt": false,
    "useSitemaps": true,
    "maxPages": 100,
    "maxDepth": 3
  }
}
```

Or programmatically:

```csharp
var config = new WebCrawlConfig
{
    BaseUrl = "https://www.clarkgravevault.com/",
    AllowedHosts = new List<string> { "clarkgravevault.com", "www.clarkgravevault.com" },
    RespectRobotsTxt = false,  // ? KEY FIX
    UseSitemaps = true,
    MaxPages = 100,
    MaxDepth = 3
};
```

### Test This

After setting `RespectRobotsTxt = false`, try crawling again. If it works now ? **Problem solved!**

---

## Solution B: Use Sitemap (Just Implemented)

### What Changed

I just added sitemap support to the `WebCrawlerService`. Now it:

1. ? Checks if `UseSitemaps = true`
2. ? Fetches `/sitemap.xml` automatically
3. ? Queues all URLs from the sitemap
4. ? Falls back to regular crawling if no sitemap

### Recommended Configuration

```json
{
  "web": {
    "baseUrl": "https://www.clarkgravevault.com/",
    "allowedHosts": ["clarkgravevault.com"],
    "respectRobotsTxt": false,
    "useSitemaps": true,
    "maxPages": 100,
    "maxDepth": 3
  }
}
```

### How It Works

When crawling starts:

```
1. Check if UseSitemaps = true
   ?
2. Fetch https://www.clarkgravevault.com/sitemap.xml
   ?
3. Parse all <loc> elements from sitemap
   ?
4. Queue all URLs (bypass normal link discovery)
   ?
5. If sitemap is empty, fall back to regular crawling
```

**Result**: All URLs from sitemap are crawled at depth 0 (no depth restrictions)

---

## Solution C: Verbose Logging (Debugging)

To understand exactly what's happening, enable debug logging:

### Step 1: Update appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "vectorapp.Configuration.WebCrawlerService": "Debug",
      "vectorapp.Configuration.WebCrawlAppService": "Debug"
    }
  }
}
```

### Step 2: Look for These Log Messages

? **Good signs (crawler working):**
```
[INF] UseSitemaps enabled - attempting to fetch sitemap.xml...
[INF] Fetched 45 URLs from sitemap
[INF] Extracted 12 valid links from https://www.clarkgravevault.com/
[INF] Crawling: https://www.clarkgravevault.com/about (depth: 0)
```

? **Bad signs (crawler failing):**
```
[WRN] Sitemap not found at https://www.clarkgravevault.com/sitemap.xml
[DBG] No anchor tags found on page https://www.clarkgravevault.com/
[DBG] URL https://www.clarkgravevault.com/about rejected by host filter
[ERR] robots.txt blocked crawling
```

### Step 3: Check the Logs

Look at your application logs or the Output window in Visual Studio for crawler debug messages.

---

## Solution D: Fix Host Filter (If Needed)

### The Problem

Your configuration might have incorrect `AllowedHosts`:

```json
{
  "web": {
    "allowedHosts": ["example.com"]  // Missing www variant
  }
}
```

Then URLs like `https://www.clarkgravevault.com/about` get rejected.

### The Fix

Always include both variants:

```json
{
  "web": {
    "allowedHosts": [
      "clarkgravevault.com",
      "www.clarkgravevault.com"
    ]
  }
}
```

Or just the domain (the code handles www automatically):

```json
{
  "web": {
    "allowedHosts": ["clarkgravevault.com"]
  }
}
```

---

## Solution E: Force Crawl with Allow Patterns

If the above don't work, use explicit allow patterns:

```json
{
  "web": {
    "baseUrl": "https://www.clarkgravevault.com/",
    "allowPatterns": [
      "^https://www\\.clarkgravevault\\.com/.*"
    ],
    "denyPatterns": [
      "\\.pdf$",
      "\\?.*"
    ],
    "respectRobotsTxt": false,
    "useSitemaps": true,
    "maxPages": 100,
    "maxDepth": 3
  }
}
```

This says:
- ? **Allow**: All pages under www.clarkgravevault.com
- ? **Deny**: PDF files and pages with query strings
- ? **Deny**: robots.txt restrictions

---

## Implementation Steps

### Step 1: Update Configuration

Edit your WebChat dataset's agent configuration to:

```json
{
  "web": {
    "baseUrl": "https://www.clarkgravevault.com/",
    "allowedHosts": ["clarkgravevault.com", "www.clarkgravevault.com"],
    "allowPatterns": [],
    "denyPatterns": [],
    "respectRobotsTxt": false,
    "useSitemaps": true,
    "maxPages": 100,
    "maxDepth": 3,
    "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
  },
  "chunking": {
    "maxChars": 1000,
    "overlapChars": 100
  },
  "retrieval": {
    "topK": 5
  }
}
```

### Step 2: Re-run Crawl

1. Clear existing chunks (if you want fresh start)
2. Click "Crawl Website"
3. Monitor the logs for progress

### Step 3: Verify Results

Check if you now have:
- ? Multiple pages in CrawledUrls
- ? More than 100 chunks created
- ? Embeddings calculated for all chunks

---

## Testing Workflow

### Test 1: Check If Sitemap Exists

```bash
# In browser, visit:
https://www.clarkgravevault.com/sitemap.xml

# If it returns XML with <loc> elements ? Sitemap exists
# If 404 ? No sitemap
```

### Test 2: Simulate Crawler

```bash
# In PowerShell:
$url = "https://www.clarkgravevault.com/"
$response = Invoke-WebRequest -Uri $url
$response.Links | Where-Object { $_.href -match "^/|http" } | Select-Object href | Head -20

# Shows if static HTML has links
```

### Test 3: Check robots.txt

```bash
# In browser:
https://www.clarkgravevault.com/robots.txt

# Look for:
# User-agent: *
# Disallow: /

# If this exists ? crawler was blocked
```

### Test 4: Run Crawl with Debug Logs

1. Set logging level to Debug
2. Run the crawl
3. Check logs for:
   - Sitemap fetch attempt
   - Links extracted
   - URLs queued
   - Pages crawled

---

## Complete Working Example

Here's the optimal configuration for most websites:

```json
{
  "web": {
    "baseUrl": "https://www.clarkgravevault.com/",
    "allowedHosts": ["clarkgravevault.com"],
    "allowPatterns": [],
    "denyPatterns": [
      "\\.pdf$",
      "\\.doc",
      "\\.xls",
      "\\?.*",
      "/contact",
      "/search"
    ],
    "respectRobotsTxt": false,
    "useSitemaps": true,
    "maxPages": 100,
    "maxDepth": 3,
    "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
  },
  "chunking": {
    "maxChars": 1000,
    "overlapChars": 100
  },
  "retrieval": {
    "topK": 5
  }
}
```

This configuration:
- ? Disables robots.txt blocking
- ? Enables sitemap crawling
- ? Skips PDFs, docs, and query strings
- ? Crawls up to 3 levels deep
- ? Limits to 100 pages

---

## Code Changes Made

### What I Fixed

1. ? **Implemented Sitemap Support** in `WebCrawlerService.cs`
   - Added `FetchSitemapUrlsAsync()` method
   - Automatically fetches `/sitemap.xml` if `UseSitemaps = true`
   - Queues all sitemap URLs for crawling

2. ? **Updated CrawlWebsiteAsync()** to use sitemap first
   - Checks `UseSitemaps` setting
   - Attempts sitemap before regular crawling
   - Falls back gracefully if sitemap not found

3. ? **Better Logging** for debugging
   - Logs when sitemap is fetched
   - Logs URL count from sitemap
   - Logs fallback to regular crawling

### What You Need To Do

1. **Configure**: Set `respectRobotsTxt: false` and `useSitemaps: true`
2. **Rebuild**: `dotnet build`
3. **Test**: Run crawl and check logs
4. **Verify**: Should see multiple pages crawled

---

## Troubleshooting Checklist

| Issue | Solution | Verify |
|-------|----------|--------|
| Only 1 page crawled | Set `respectRobotsTxt: false` | Check logs for "Disallow" message |
| Still only 1 page | Enable `useSitemaps: true` | Check logs for sitemap fetch |
| 0 links extracted | Website uses JavaScript | Use browser devtools to see if links exist in source |
| Pages rejected | Fix `allowedHosts` | Ensure `www.` variants included |
| Chunking errors | Increase `maxChars` | Check if pages are too large |

---

## Advanced: JavaScript Rendering

If nothing above works, the website likely uses JavaScript to load content. In that case, you'll need:

```csharp
// Install: Microsoft.Playwright
// Or: Selenium.WebDriver

private async Task<string> GetHtmlWithJavaScriptAsync(string url)
{
    var browser = await Playwright.CreateAsync().Chromium.LaunchAsync();
    var page = await browser.NewPageAsync();
    
    await page.GotoAsync(url, new() { WaitUntil = WaitUntilState.NetworkIdle });
    
    var content = await page.ContentAsync();
    await browser.CloseAsync();
    
    return content;
}
```

This would replace the current `CrawlPageAsync()` method to render JavaScript before parsing HTML.

---

## Summary

Your crawler issue is likely caused by **robots.txt blocking** or **missing sitemap support**.

? **The fix**:
1. Set `respectRobotsTxt: false`
2. Set `useSitemaps: true`
3. Rebuild
4. Re-run crawl

? **Expected result**: Multiple pages crawled instead of just 1

**Try this now and let me know if it works!**

---

**Build Status**: ? SUCCESS
**Changes Made**: ? COMPLETE
**Ready to Test**: ? YES
