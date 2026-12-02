# WebCrawl Job Status Tracking API - Complete Guide

## Overview

The WebCrawl job tracking endpoints provide full visibility into website crawl operations for WebChat datasets. These endpoints allow you to monitor queued, running, completed, and failed jobs.

## Endpoints Summary

| Endpoint | Method | Purpose | Permission |
|----------|--------|---------|-----------|
| `/api/webcrawl/crawl` | POST | Submit a crawl job | Pages_Datasets_Edit |
| `/api/webcrawl/job/{jobId}` | GET | Get job status | Pages_Datasets |
| `/api/webcrawl/job/{jobId}/pages` | GET | Get page audit details | Pages_Datasets |
| `/api/webcrawl/dataset/{datasetId}/jobs` | GET | Get recent jobs for dataset | Pages_Datasets |
| `/api/webcrawl/configuration/{datasetId}` | GET | Get configuration | Pages_Datasets |
| `/api/webcrawl/configuration/{datasetId}` | PUT | Update configuration | Pages_Datasets_Edit |

---

## Detailed Endpoint Reference

### 1. Submit Crawl Job

**Endpoint:** `POST /api/webcrawl/crawl`

**Permission Required:** `Pages_Datasets_Edit`

**Description:** Submits a website crawl request. The job is queued and runs asynchronously in the background.

**Request Body:**
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "baseUrlOverride": "https://example.com",
  "clearExistingChunks": false,
  "calculateEmbeddingsAfter": true
}
```

**Request Parameters:**
- `datasetId` (required): GUID of the WebChat dataset
- `baseUrlOverride` (optional): Override the base URL from configuration
- `clearExistingChunks` (optional): Clear existing chunks before crawling (default: false)
- `calculateEmbeddingsAfter` (optional): Calculate embeddings for new chunks (default: true)

**Response (Success):**
```json
{
  "success": true,
  "message": "Web crawl job queued successfully. Job ID: 660e8400-e29b-41d4-a716-446655440001. The crawl will run in the background and may take several minutes. You can check the status using the job ID.",
  "pagesCrawled": 0,
  "chunksCreated": 0,
  "chunksUpdated": 0,
  "crawledUrls": [],
  "warnings": [],
  "errors": [],
  "duration": "00:00:00"
}
```

**Response (Error):**
```json
{
  "success": false,
  "message": "Dataset not found.",
  "errors": ["Dataset not found."]
}
```

**Status Codes:**
- `200 OK` - Job queued successfully
- `400 Bad Request` - Invalid request or validation error
- `401 Unauthorized` - Not authenticated
- `403 Forbidden` - Missing permission

**Example cURL:**
```bash
curl -X POST "https://api.example.com/api/webcrawl/crawl" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "baseUrlOverride": "https://example.com",
    "clearExistingChunks": false,
    "calculateEmbeddingsAfter": true
  }'
```

---

### 2. Get Job Status

**Endpoint:** `GET /api/webcrawl/job/{jobId}`

**Permission Required:** `Pages_Datasets`

**Description:** Retrieves the current status of a crawl job.

**Path Parameters:**
- `jobId` (required): GUID of the crawl job

**Response:**
```json
{
  "jobId": "660e8400-e29b-41d4-a716-446655440001",
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "baseUrl": "https://example.com",
  "status": "Running",
  "startTime": "2025-06-15T10:30:00Z",
  "completionTime": null,
  "durationMilliseconds": null,
  "pagesAttempted": 5,
  "pagesSucceeded": 4,
  "pagesFailed": 1,
  "chunksCreated": 24,
  "chunksUpdated": 0,
  "formattedDuration": "N/A",
  "summary": "Crawling in progress...",
  "errorMessage": null,
  "creationTime": "2025-06-15T10:30:00Z",
  "successPercentage": 80.0
}
```

**Response Fields:**
- `status`: One of `Queued`, `Running`, `Completed`, `Failed`, `Cancelled`
- `pagesAttempted`: Total pages attempted
- `pagesSucceeded`: Successfully crawled pages
- `pagesFailed`: Failed pages
- `chunksCreated`: New chunks created
- `chunksUpdated`: Existing chunks updated
- `successPercentage`: Success rate (succeeded/attempted * 100)
- `formattedDuration`: Human-readable duration (e.g., "2m 30s")

**Example cURL:**
```bash
curl -X GET "https://api.example.com/api/webcrawl/job/660e8400-e29b-41d4-a716-446655440001" \
  -H "Authorization: Bearer <REDACTED>"
```

**JavaScript Example:**
```javascript
const jobId = '660e8400-e29b-41d4-a716-446655440001';
const response = await fetch(`/api/webcrawl/job/${jobId}`, {
  headers: {
    'Authorization': 'Bearer ' + token
  }
});
const jobStatus = await response.json();
console.log(`Job Status: ${jobStatus.status}`);
console.log(`Pages: ${jobStatus.pagesSucceeded}/${jobStatus.pagesAttempted}`);
console.log(`Success Rate: ${jobStatus.successPercentage}%`);
```

---

### 3. Get Job Page Details

**Endpoint:** `GET /api/webcrawl/job/{jobId}/pages`

**Permission Required:** `Pages_Datasets`

**Description:** Retrieves detailed audit information for each page processed during a crawl job.

**Path Parameters:**
- `jobId` (required): GUID of the crawl job

**Response:**
```json
[
  {
    "pageUrl": "https://example.com/page1",
    "httpStatusCode": 200,
    "isSuccessful": true,
    "chunksCreated": 6,
    "chunksUpdated": 0,
    "errorMessage": null,
    "durationMilliseconds": 1500,
    "pageTitle": "Example Page 1",
    "contentLength": 5432,
    "creationTime": "2025-06-15T10:30:15Z",
    "formattedDuration": "1.5s"
  },
  {
    "pageUrl": "https://example.com/page2",
    "httpStatusCode": 200,
    "isSuccessful": true,
    "chunksCreated": 8,
    "chunksUpdated": 0,
    "errorMessage": null,
    "durationMilliseconds": 2100,
    "pageTitle": "Example Page 2",
    "contentLength": 7654,
    "creationTime": "2025-06-15T10:30:18Z",
    "formattedDuration": "2.1s"
  },
  {
    "pageUrl": "https://example.com/error-page",
    "httpStatusCode": 404,
    "isSuccessful": false,
    "chunksCreated": 0,
    "chunksUpdated": 0,
    "errorMessage": "Page not found",
    "durationMilliseconds": 800,
    "pageTitle": null,
    "contentLength": 0,
    "creationTime": "2025-06-15T10:30:22Z",
    "formattedDuration": "0.8s"
  }
]
```

**Response Fields (per page):**
- `pageUrl`: URL of the crawled page
- `httpStatusCode`: HTTP status code (200, 404, etc.)
- `isSuccessful`: Whether the page was successfully crawled
- `chunksCreated`: Number of chunks created from this page
- `chunksUpdated`: Number of existing chunks updated
- `errorMessage`: Error message if page failed
- `durationMilliseconds`: Time taken to crawl this page
- `pageTitle`: Title extracted from page
- `contentLength`: Size of extracted content in bytes

**Example cURL:**
```bash
curl -X GET "https://api.example.com/api/webcrawl/job/660e8400-e29b-41d4-a716-446655440001/pages" \
  -H "Authorization: Bearer <REDACTED>"
```

**JavaScript Example:**
```javascript
const jobId = '660e8400-e29b-41d4-a716-446655440001';
const response = await fetch(`/api/webcrawl/job/${jobId}/pages`, {
  headers: {
    'Authorization': 'Bearer ' + token
  }
});
const pageDetails = await response.json();

pageDetails.forEach(page => {
  if (page.isSuccessful) {
    console.log(`? ${page.pageUrl} - ${page.chunksCreated} chunks`);
  } else {
    console.log(`? ${page.pageUrl} - ${page.errorMessage}`);
  }
});
```

---

### 4. Get Recent Jobs for Dataset

**Endpoint:** `GET /api/webcrawl/dataset/{datasetId}/jobs`

**Permission Required:** `Pages_Datasets`

**Description:** Retrieves recent crawl jobs for a dataset.

**Path Parameters:**
- `datasetId` (required): GUID of the dataset

**Query Parameters:**
- `limit` (optional): Maximum number of jobs to return (default: 10, max: 100)

**Response:**
```json
[
  {
    "jobId": "660e8400-e29b-41d4-a716-446655440003",
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "baseUrl": "https://example.com",
    "status": "Completed",
    "startTime": "2025-06-15T09:00:00Z",
    "completionTime": "2025-06-15T09:15:30Z",
    "durationMilliseconds": 930000,
    "pagesAttempted": 15,
    "pagesSucceeded": 15,
    "pagesFailed": 0,
    "chunksCreated": 120,
    "chunksUpdated": 5,
    "formattedDuration": "15m 30s",
    "summary": "Successfully crawled 15 pages",
    "errorMessage": null,
    "creationTime": "2025-06-15T09:00:00Z",
    "successPercentage": 100.0
  },
  {
    "jobId": "660e8400-e29b-41d4-a716-446655440002",
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "baseUrl": "https://example.com",
    "status": "Completed",
    "startTime": "2025-06-14T14:30:00Z",
    "completionTime": "2025-06-14T14:42:15Z",
    "durationMilliseconds": 735000,
    "pagesAttempted": 12,
    "pagesSucceeded": 11,
    "pagesFailed": 1,
    "chunksCreated": 98,
    "chunksUpdated": 0,
    "formattedDuration": "12m 15s",
    "summary": "Successfully crawled 11 of 12 pages",
    "errorMessage": null,
    "creationTime": "2025-06-14T14:30:00Z",
    "successPercentage": 91.7
  }
]
```

**Example cURL:**
```bash
curl -X GET "https://api.example.com/api/webcrawl/dataset/550e8400-e29b-41d4-a716-446655440000/jobs?limit=5" \
  -H "Authorization: Bearer <REDACTED>"
```

**JavaScript Example:**
```javascript
const datasetId = '550e8400-e29b-41d4-a716-446655440000';
const response = await fetch(`/api/webcrawl/dataset/${datasetId}/jobs?limit=5`, {
  headers: {
    'Authorization': 'Bearer ' + token
  }
});
const recentJobs = await response.json();

recentJobs.forEach(job => {
  console.log(`${job.status}: ${job.pagesSucceeded}/${job.pagesAttempted} pages - ${job.chunksCreated} chunks`);
});
```

---

### 5. Get WebChat Configuration

**Endpoint:** `GET /api/webcrawl/configuration/{datasetId}`

**Permission Required:** `Pages_Datasets`

**Description:** Retrieves the WebChat configuration for a dataset.

**Path Parameters:**
- `datasetId` (required): GUID of the dataset

**Response:**
```json
{
  "web": {
    "baseUrl": "https://example.com",
    "followSubdomains": true,
    "maxDepth": 5,
    "excludePatterns": [
      "/admin/*",
      "/private/*"
    ],
    "includePatterns": [],
    "respectRobotsTxt": true
  },
  "chunking": {
    "chunkSize": 1000,
    "overlapSize": 200,
    "splitSentences": true
  },
  "retrieval": {
    "topK": 5,
    "similarityThreshold": 0.7
  }
}
```

**Example cURL:**
```bash
curl -X GET "https://api.example.com/api/webcrawl/configuration/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer <REDACTED>"
```

---

### 6. Update WebChat Configuration

**Endpoint:** `PUT /api/webcrawl/configuration/{datasetId}`

**Permission Required:** `Pages_Datasets_Edit`

**Description:** Updates the WebChat configuration for a dataset.

**Path Parameters:**
- `datasetId` (required): GUID of the dataset

**Request Body:**
```json
{
  "web": {
    "baseUrl": "https://example.com",
    "followSubdomains": true,
    "maxDepth": 5,
    "excludePatterns": [
      "/admin/*",
      "/private/*"
    ],
    "includePatterns": [],
    "respectRobotsTxt": true
  },
  "chunking": {
    "chunkSize": 1000,
    "overlapSize": 200,
    "splitSentences": true
  },
  "retrieval": {
    "topK": 5,
    "similarityThreshold": 0.7
  }
}
```

**Response:**
```
204 No Content
```

**Example cURL:**
```bash
curl -X PUT "https://api.example.com/api/webcrawl/configuration/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json" \
  -d '{
    "web": {
      "baseUrl": "https://example.com",
      "followSubdomains": true,
      "maxDepth": 5,
      "excludePatterns": ["/admin/*"],
      "includePatterns": [],
      "respectRobotsTxt": true
    },
    "chunking": {
      "chunkSize": 1000,
      "overlapSize": 200,
      "splitSentences": true
    },
    "retrieval": {
      "topK": 5,
      "similarityThreshold": 0.7
    }
  }'
```

---

## Job Status Values

| Status | Description |
|--------|-------------|
| `Queued` | Job is waiting to be processed |
| `Running` | Job is currently executing |
| `Completed` | Job completed successfully |
| `Failed` | Job failed during execution |
| `Cancelled` | Job was cancelled by user |

---

## Polling Pattern for Job Completion

To monitor a job until completion, use this polling pattern:

**JavaScript:**
```javascript
async function pollJobStatus(jobId, maxWaitMs = 3600000, pollIntervalMs = 5000) {
  const startTime = Date.now();
  
  while (Date.now() - startTime < maxWaitMs) {
    const response = await fetch(`/api/webcrawl/job/${jobId}`, {
      headers: {
        'Authorization': 'Bearer ' + token
      }
    });
    
    const job = await response.json();
    
    console.log(`Job Status: ${job.status} - ${job.pagesSucceeded}/${job.pagesAttempted} pages`);
    
    if (['Completed', 'Failed', 'Cancelled'].includes(job.status)) {
      return job;
    }
    
    // Wait before polling again
    await new Promise(resolve => setTimeout(resolve, pollIntervalMs));
  }
  
  throw new Error('Job polling timeout exceeded');
}

// Usage
const jobStatus = await pollJobStatus('660e8400-e29b-41d4-a716-446655440001');
console.log(`Job ${jobStatus.jobId} completed with status: ${jobStatus.status}`);

if (jobStatus.status === 'Completed') {
  console.log(`Created ${jobStatus.chunksCreated} chunks, Updated ${jobStatus.chunksUpdated} chunks`);
}
```

---

## Complete Workflow Example

**JavaScript:**
```javascript
const datasetId = '550e8400-e29b-41d4-a716-446655440000';

// 1. Submit a crawl job
console.log('Submitting crawl job...');
const crawlResponse = await fetch('/api/webcrawl/crawl', {
  method: 'POST',
  headers: {
    'Authorization': 'Bearer ' + token,
    'Content-Type': 'application/json'
  },
  body: JSON.stringify({
    datasetId: datasetId,
    baseUrlOverride: 'https://example.com',
    clearExistingChunks: false,
    calculateEmbeddingsAfter: true
  })
});

const crawlResult = await crawlResponse.json();
const jobId = crawlResult.jobId;
console.log(`Job submitted: ${jobId}`);

// 2. Poll for job completion
console.log('Waiting for job to complete...');
let jobStatus;
while (true) {
  const response = await fetch(`/api/webcrawl/job/${jobId}`, {
    headers: {
      'Authorization': 'Bearer ' + token
    }
  });
  
  jobStatus = await response.json();
  console.log(`Status: ${jobStatus.status} - ${jobStatus.pagesSucceeded}/${jobStatus.pagesAttempted} pages - ${jobStatus.chunksCreated} chunks`);
  
  if (['Completed', 'Failed', 'Cancelled'].includes(jobStatus.status)) {
    break;
  }
  
  await new Promise(resolve => setTimeout(resolve, 5000));
}

// 3. Get detailed page information
if (jobStatus.status === 'Completed') {
  console.log('Getting page details...');
  const pagesResponse = await fetch(`/api/webcrawl/job/${jobId}/pages`, {
    headers: {
      'Authorization': 'Bearer ' + token
    }
  });
  
  const pageDetails = await pagesResponse.json();
  pageDetails.forEach(page => {
    if (page.isSuccessful) {
      console.log(`? ${page.pageUrl} - ${page.chunksCreated} chunks`);
    } else {
      console.log(`? ${page.pageUrl} - ${page.errorMessage}`);
    }
  });
}

// 4. Get recent jobs
console.log('Getting recent jobs...');
const jobsResponse = await fetch(`/api/webcrawl/dataset/${datasetId}/jobs?limit=5`, {
  headers: {
    'Authorization': 'Bearer ' + token
  }
});

const recentJobs = await jobsResponse.json();
console.log('Recent jobs:');
recentJobs.forEach(job => {
  console.log(`- ${job.creationTime}: ${job.status} (${job.pagesSucceeded}/${job.pagesAttempted} pages)`);
});
```

---

## Error Handling

All endpoints return standard HTTP status codes:

- `200 OK` - Request successful
- `204 No Content` - Request successful (no response body)
- `400 Bad Request` - Invalid request format or validation error
- `401 Unauthorized` - Missing or invalid authentication token
- `403 Forbidden` - User lacks required permission
- `404 Not Found` - Job, dataset, or configuration not found
- `500 Internal Server Error` - Server error

Error responses follow this format:

```json
{
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Invalid request format",
    "details": [
      "datasetId is required"
    ]
  }
}
```

---

## Permission Requirements

| Endpoint | Permission | Description |
|----------|-----------|-------------|
| POST `/crawl` | Pages_Datasets_Edit | Create/submit new crawl jobs |
| GET `/job/{jobId}` | Pages_Datasets | View job status |
| GET `/job/{jobId}/pages` | Pages_Datasets | View page audit details |
| GET `/dataset/{datasetId}/jobs` | Pages_Datasets | View dataset jobs |
| GET `/configuration/{datasetId}` | Pages_Datasets | View configuration |
| PUT `/configuration/{datasetId}` | Pages_Datasets_Edit | Update configuration |

---

## Rate Limiting

For high-frequency polling, consider:
- Polling interval: 5-30 seconds recommended
- Maximum wait time: Set to 1-2 hours for large crawls
- Backoff strategy: Increase interval for subsequent polls (e.g., start at 5s, increase to 30s)

---

## See Also

- [WebCrawl Background Job Implementation](WEB_CRAWL_BACKGROUND_JOB_IMPLEMENTATION.md)
- [WebChat Agent Configuration Guide](WEBCHAT_AGENT_EXECUTOR_GUIDE.md)
- [Knowledge Chunks API](CHAT_API_QUICK_REFERENCE.md)
