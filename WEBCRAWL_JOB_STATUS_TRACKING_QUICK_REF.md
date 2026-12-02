# WebCrawl Job Status Tracking - Quick Reference

## New Endpoints Added

```
? GET    /api/webcrawl/job/{jobId}                    - Get job status
? GET    /api/webcrawl/job/{jobId}/pages              - Get page audit details
? GET    /api/webcrawl/dataset/{datasetId}/jobs       - Get recent jobs for dataset
? POST   /api/webcrawl/crawl                          - Submit crawl (existing)
? GET    /api/webcrawl/configuration/{datasetId}      - Get config (existing)
? PUT    /api/webcrawl/configuration/{datasetId}      - Update config (existing)
```

## Job Status Values

| Status | Meaning |
|--------|---------|
| `Queued` | Waiting to start |
| `Running` | Currently processing |
| `Completed` | Done - check results |
| `Failed` | Error occurred |
| `Cancelled` | User stopped it |

## Typical Workflow

```javascript
// 1. Start a crawl
const jobResult = await POST('/api/webcrawl/crawl', {
  datasetId: '...',
  clearExistingChunks: false,
  calculateEmbeddingsAfter: true
});
const jobId = jobResult.jobId;

// 2. Poll for status
while (true) {
  const status = await GET(`/api/webcrawl/job/${jobId}`);
  console.log(`${status.status}: ${status.pagesSucceeded}/${status.pagesAttempted} pages`);
  
  if (['Completed', 'Failed', 'Cancelled'].includes(status.status)) {
    break;
  }
  
  await sleep(5000); // Wait 5 seconds before next poll
}

// 3. View results
if (status.status === 'Completed') {
  const pages = await GET(`/api/webcrawl/job/${jobId}/pages`);
  pages.forEach(p => {
    console.log(`${p.pageUrl}: ${p.chunksCreated} chunks`);
  });
}
```

## Key Response Fields

### Job Status Response
```json
{
  "status": "Running|Completed|Failed|Queued|Cancelled",
  "pagesAttempted": 15,
  "pagesSucceeded": 14,
  "pagesFailed": 1,
  "chunksCreated": 120,
  "chunksUpdated": 5,
  "successPercentage": 93.3,
  "formattedDuration": "15m 30s"
}
```

### Page Audit Response (Array)
```json
[
  {
    "pageUrl": "https://...",
    "httpStatusCode": 200,
    "isSuccessful": true,
    "chunksCreated": 6,
    "errorMessage": null,
    "formattedDuration": "1.5s"
  }
]
```

### Recent Jobs Response (Array)
```json
[
  {
    "jobId": "...",
    "status": "Completed",
    "pagesAttempted": 15,
    "chunksCreated": 120,
    "successPercentage": 100.0,
    "formattedDuration": "15m"
  }
]
```

## Permissions Required

| Action | Permission |
|--------|-----------|
| Start crawl | `Pages_Datasets_Edit` |
| View job status | `Pages_Datasets` |
| View page details | `Pages_Datasets` |
| View dataset jobs | `Pages_Datasets` |

## Quick Polling Pattern

```javascript
async function waitForJob(jobId, timeoutMs = 3600000) {
  const startTime = Date.now();
  
  while (Date.now() - startTime < timeoutMs) {
    const job = await GET(`/api/webcrawl/job/${jobId}`);
    
    if (['Completed', 'Failed', 'Cancelled'].includes(job.status)) {
      return job;
    }
    
    await new Promise(r => setTimeout(r, 5000)); // 5 second interval
  }
  
  throw new Error('Job timeout');
}
```

## Troubleshooting

**Job stuck in "Queued"?**
- Check background job service is running
- Check Hangfire dashboard

**Job stuck in "Running"?**
- Check browser crawling service status
- Check system resources
- Check logs for errors

**Pages showing "Failed"?**
- Check HTTP status code
- Check error message for details
- Verify page is publicly accessible

## Files Modified

1. ? `IWebCrawlAppService.cs` - Added 3 new methods to interface
2. ? `WebCrawlAppService.cs` - Already implemented methods
3. ? `WebCrawlController.cs` - Added 3 new endpoint methods
4. ? `vectorapp.xml` - Added localization strings

## Complete Endpoint Reference

See: **WEBCRAWL_JOB_STATUS_TRACKING_API.md**
