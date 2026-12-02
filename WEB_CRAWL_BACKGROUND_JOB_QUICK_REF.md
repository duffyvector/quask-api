# Web Crawl Background Job - Quick Reference

## TL;DR

Web crawling is now **asynchronous and non-blocking**. UI returns immediately with a job ID, and the crawl runs in the background.

---

## Quick Start

### Start a Crawl

```csharp
var response = await _webCrawlAppService.CrawlWebsiteAsync(new CrawlWebsiteRequest
{
    DatasetId = datasetId,
    ClearExistingChunks = true,
    CalculateEmbeddingsAfter = true
});

// Returns immediately! Extract Job ID from response
var jobId = ExtractJobIdFromMessage(response.Message);
```

### Check Status

```csharp
var status = await _webCrawlAppService.GetCrawlJobStatusAsync(jobId);
// Status: Queued, Running, Completed, Failed, or Cancelled
```

### Get Page Details

```csharp
var pages = await _webCrawlAppService.GetCrawlJobPageDetailsAsync(jobId);
// Returns list of crawled pages with success/failure details
```

### Get Recent Jobs

```csharp
var recent = await _webCrawlAppService.GetRecentCrawlJobsAsync(datasetId);
// Returns last 10 crawl jobs
```

---

## Status Codes

| Status | Meaning |
|--------|---------|
| `Queued` | Waiting to start |
| `Running` | Currently crawling |
| `Completed` | Done successfully |
| `Failed` | Error occurred |
| `Cancelled` | User stopped it |

---

## Response Objects

### WebCrawlJobStatusDto
```csharp
public class WebCrawlJobStatusDto
{
    public Guid JobId { get; set; }
    public string Status { get; set; }  // Queued, Running, Completed, Failed, Cancelled
    public int PagesAttempted { get; set; }
    public int PagesSucceeded { get; set; }
    public int PagesFailed { get; set; }
    public int ChunksCreated { get; set; }
    public int ChunksUpdated { get; set; }
    public long? DurationMilliseconds { get; set; }
    public string FormattedDuration { get; set; }  // "2m 30s"
    public double SuccessPercentage { get; set; }  // 95.0
    public string Summary { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? CompletionTime { get; set; }
}
```

### WebCrawlPageAuditDto
```csharp
public class WebCrawlPageAuditDto
{
    public string PageUrl { get; set; }
    public int? HttpStatusCode { get; set; }
    public bool IsSuccessful { get; set; }
    public int ChunksCreated { get; set; }
    public int ChunksUpdated { get; set; }
    public string ErrorMessage { get; set; }
    public long? DurationMilliseconds { get; set; }
    public string PageTitle { get; set; }
    public int ContentLength { get; set; }
    public string FormattedDuration { get; set; }  // "2.5s"
}
```

---

## Usage Patterns

### Pattern 1: Fire and Forget
```csharp
var response = await _webCrawlAppService.CrawlWebsiteAsync(request);
// Job is queued, UI doesn't wait
// Return job ID to user so they can check status later
```

### Pattern 2: Poll for Completion
```csharp
var response = await _webCrawlAppService.CrawlWebsiteAsync(request);
var jobId = ExtractJobId(response.Message);

while (true)
{
    var status = await _webCrawlAppService.GetCrawlJobStatusAsync(jobId);
    
    if (status.Status == "Completed" || status.Status == "Failed")
        break;
    
    await Task.Delay(2000); // Check every 2 seconds
}
```

### Pattern 3: Get Full Audit Trail
```csharp
var status = await _webCrawlAppService.GetCrawlJobStatusAsync(jobId);
var pages = await _webCrawlAppService.GetCrawlJobPageDetailsAsync(jobId);

var failed = pages.Where(p => !p.IsSuccessful).ToList();
var slowest = pages.OrderByDescending(p => p.DurationMilliseconds).Take(5);

Console.WriteLine($"Total: {status.PagesSucceeded}/{status.PagesAttempted}");
Console.WriteLine($"Failures: {failed.Count}");
Console.WriteLine($"Chunks: Created={status.ChunksCreated}, Updated={status.ChunksUpdated}");
```

---

## Database Tables

### WebCrawlJobs
Tracks each crawl operation:
- `Id`: Job ID
- `Status`: 0=Queued, 1=Running, 2=Completed, 3=Failed, 4=Cancelled
- `PagesAttempted`, `PagesSucceeded`, `PagesFailed`
- `ChunksCreated`, `ChunksUpdated`
- `StartTime`, `CompletionTime`, `DurationMilliseconds`

### WebCrawlPageAudits
Tracks individual pages (many per job):
- `WebCrawlJobId`: Parent job
- `PageUrl`: The URL crawled
- `HttpStatusCode`: HTTP response code
- `IsSuccessful`: True if crawled successfully
- `ChunksCreated`, `ChunksUpdated`: Chunks from this page
- `DurationMilliseconds`: How long this page took
- `ErrorMessage`: If failed, what went wrong

---

## Key Changes from Before

| Before | After |
|--------|-------|
| Synchronous | Asynchronous |
| Blocked UI | Returns immediately |
| Timeout risk (10-30 min) | No timeout |
| No detailed audit | Full page audit trail |
| Hard to debug failures | Easy to see which pages failed |
| Single job at a time | Can run parallel jobs |

---

## Common Queries

**Find failed pages:**
```csharp
var failed = pages.Where(p => !p.IsSuccessful).ToList();
```

**Find slowest pages:**
```csharp
var slowest = pages.OrderByDescending(p => p.DurationMilliseconds).Take(10);
```

**Calculate success rate:**
```csharp
var successRate = (status.PagesSucceeded * 100.0) / status.PagesAttempted;
// Or use: status.SuccessPercentage
```

**Format duration for display:**
```csharp
// Already done for you!
var formatted = status.FormattedDuration;  // "2m 30s"
var pageFormatted = page.FormattedDuration; // "2.5s"
```

---

## Monitoring Queries

**Active jobs:**
```sql
SELECT * FROM WebCrawlJobs 
WHERE Status IN (0, 1)  -- Queued or Running
ORDER BY CreationTime DESC;
```

**Failed pages in last job:**
```sql
SELECT * FROM WebCrawlPageAudits
WHERE WebCrawlJobId = @jobId AND IsSuccessful = 0;
```

**Average page crawl time:**
```sql
SELECT AVG(DurationMilliseconds) as AvgMs,
       MAX(DurationMilliseconds) as MaxMs
FROM WebCrawlPageAudits
WHERE WebCrawlJobId = @jobId;
```

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| Job never starts | Check background jobs are enabled in appsettings.json |
| Status always "Queued" | Check no errors in logs |
| Pages not audited | Verify migration ran (`dotnet ef database update`) |
| Old API not working | The sync API has been removed, must use async version |

---

## Files Modified/Created

**New:**
- `WebCrawlJob.cs` - Core entities and status enum
- `WebCrawlBackgroundJobArgs.cs` - Job arguments
- `WebCrawlBackgroundJob.cs` - Background job implementation
- `WebCrawlJobStatusDtos.cs` - Response DTOs
- Migration file - Database schema

**Modified:**
- `WebCrawlAppService.cs` - Now queues jobs instead of executing synchronously
- `vectorappDbContext.cs` - Added DbSets and model config

---

## API Endpoints (if exposed)

```
POST   /api/WebCrawl/CrawlWebsite           ? Start crawl (returns job ID)
GET    /api/WebCrawl/CrawlJobStatus         ? Get job status
GET    /api/WebCrawl/CrawlJobPageDetails    ? Get page audit trail
GET    /api/WebCrawl/RecentCrawlJobs        ? Get recent jobs
```

---

## Performance Impact

? **Positive:**
- UI is no longer blocked
- Multiple crawls can run in parallel
- No more long-running request timeouts

?? **Considerations:**
- Background jobs must be processed by ABP background job service
- Database overhead for tracking pages
- Memory usage depends on crawl size

---

## Best Practices

1. **Always store the Job ID** so users can check progress
2. **Poll status periodically** if you need to wait for completion
3. **Get page audit for debugging** when something fails
4. **Check success rate** before processing results
5. **Monitor via database** for production systems

---

## Summary

? Web crawls now run in background  
? UI is non-blocking  
? Full audit trail of every page  
? Real-time status updates  
? Production ready  

Start using the async methods immediately!

