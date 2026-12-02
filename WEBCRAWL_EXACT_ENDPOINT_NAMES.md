# WebCrawl Endpoints - Exact Names Reference

## ? All Endpoint Names

### New Endpoints (3 Added)

```
GET  /api/webcrawl/job/{jobId}
GET  /api/webcrawl/job/{jobId}/pages
GET  /api/webcrawl/dataset/{datasetId}/jobs
```

### Existing Endpoints (Still Available)

```
POST /api/webcrawl/crawl
GET  /api/webcrawl/configuration/{datasetId}
PUT  /api/webcrawl/configuration/{datasetId}
```

---

## ?? Quick Endpoint Reference

### 1. Get Job Status
```
Endpoint:    GET /api/webcrawl/job/{jobId}
Method:      GET
Path Param:  jobId (Guid)
Permission:  Pages_Datasets
Response:    WebCrawlJobStatusDto
```

**Example:**
```
https://api.example.com/api/webcrawl/job/550e8400-e29b-41d4-a716-446655440001
```

---

### 2. Get Page Details
```
Endpoint:    GET /api/webcrawl/job/{jobId}/pages
Method:      GET
Path Param:  jobId (Guid)
Permission:  Pages_Datasets
Response:    List<WebCrawlPageAuditDto>
```

**Example:**
```
https://api.example.com/api/webcrawl/job/550e8400-e29b-41d4-a716-446655440001/pages
```

---

### 3. Get Recent Jobs
```
Endpoint:    GET /api/webcrawl/dataset/{datasetId}/jobs
Method:      GET
Path Params: datasetId (Guid)
Query Params: limit (int, optional, default: 10)
Permission:  Pages_Datasets
Response:    List<WebCrawlJobStatusDto>
```

**Examples:**
```
https://api.example.com/api/webcrawl/dataset/550e8400-e29b-41d4-a716-446655440000/jobs
https://api.example.com/api/webcrawl/dataset/550e8400-e29b-41d4-a716-446655440000/jobs?limit=5
https://api.example.com/api/webcrawl/dataset/550e8400-e29b-41d4-a716-446655440000/jobs?limit=20
```

---

## ?? Endpoint Chain

When building a complete workflow, use endpoints in this order:

```
1. Submit Job
   POST /api/webcrawl/crawl
   ?
2. Get Job ID from response
   (extract jobId from response)
   ?
3. Poll Job Status
   GET /api/webcrawl/job/{jobId}
   (repeat until status is Completed/Failed/Cancelled)
   ?
4. View Page Details
   GET /api/webcrawl/job/{jobId}/pages
   ?
5. (Optional) View Recent Jobs
   GET /api/webcrawl/dataset/{datasetId}/jobs?limit=10
```

---

## ?? cURL Examples

### Get Job Status
```bash
curl -X GET \
  "https://api.example.com/api/webcrawl/job/550e8400-e29b-41d4-a716-446655440001" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json"
```

### Get Page Details
```bash
curl -X GET \
  "https://api.example.com/api/webcrawl/job/550e8400-e29b-41d4-a716-446655440001/pages" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json"
```

### Get Recent Jobs (with limit)
```bash
curl -X GET \
  "https://api.example.com/api/webcrawl/dataset/550e8400-e29b-41d4-a716-446655440000/jobs?limit=10" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json"
```

---

## ?? Query String Parameters

### For `/api/webcrawl/dataset/{datasetId}/jobs`

**limit** (optional)
- Type: integer
- Default: 10
- Min: 1
- Max: 100
- Example: `?limit=20`

All other endpoints don't accept query parameters.

---

## ?? HTTP Methods by Endpoint

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/webcrawl/job/{jobId}` | **GET** | Read-only, get job status |
| `/api/webcrawl/job/{jobId}/pages` | **GET** | Read-only, get page details |
| `/api/webcrawl/dataset/{datasetId}/jobs` | **GET** | Read-only, get job list |
| `/api/webcrawl/crawl` | **POST** | Create new crawl job |
| `/api/webcrawl/configuration/{datasetId}` | **GET** | Read configuration |
| `/api/webcrawl/configuration/{datasetId}` | **PUT** | Update configuration |

---

## ??? Path Parameter Details

### {jobId}
- Type: `Guid` (Universally Unique Identifier)
- Format: `550e8400-e29b-41d4-a716-446655440000`
- Required: Yes
- Obtained from: POST /api/webcrawl/crawl response

### {datasetId}
- Type: `Guid`
- Format: `550e8400-e29b-41d4-a716-446655440000`
- Required: Yes
- Obtained from: Your application's dataset configuration

---

## ?? HTTP Response Codes

### Success Responses

| Code | Meaning | Endpoints |
|------|---------|-----------|
| `200` | OK - Request successful, body included | GET endpoints |
| `204` | No Content - Request successful, no body | PUT /configuration |

### Client Error Responses

| Code | Meaning | When |
|------|---------|------|
| `400` | Bad Request | Invalid request format |
| `401` | Unauthorized | Missing/invalid token |
| `403` | Forbidden | Missing permission |
| `404` | Not Found | Job/dataset not found |

### Server Error Responses

| Code | Meaning | When |
|------|---------|------|
| `500` | Server Error | Unexpected error |

---

## ?? Testing Individual Endpoints

### Test 1: Get Job Status
```bash
# Replace with actual jobId
curl -H "Authorization: Bearer TOKEN" \
  https://api.example.com/api/webcrawl/job/YOUR_JOB_ID
```

**Expected Response (200):**
```json
{
  "jobId": "...",
  "status": "Completed",
  "pagesAttempted": 10,
  "pagesSucceeded": 10,
  "chunksCreated": 50
}
```

### Test 2: Get Page Details
```bash
# Replace with actual jobId
curl -H "Authorization: Bearer TOKEN" \
  https://api.example.com/api/webcrawl/job/YOUR_JOB_ID/pages
```

**Expected Response (200):**
```json
[
  {
    "pageUrl": "https://...",
    "isSuccessful": true,
    "chunksCreated": 5
  }
]
```

### Test 3: Get Recent Jobs
```bash
# Replace with actual datasetId
curl -H "Authorization: Bearer TOKEN" \
  https://api.example.com/api/webcrawl/dataset/YOUR_DATASET_ID/jobs?limit=5
```

**Expected Response (200):**
```json
[
  {
    "jobId": "...",
    "status": "Completed",
    "pagesSucceeded": 10
  }
]
```

---

## ?? Endpoint Relationships

```
Crawl Submission
    ?
    POST /api/webcrawl/crawl
    ?
    Returns: jobId
    ?
Job Monitoring
    ??? GET /api/webcrawl/job/{jobId}
    ?   ??? Check status until Completed/Failed
    ?
Job Results
    ??? GET /api/webcrawl/job/{jobId}/pages
    ?   ??? View page-by-page details
    ?
Job History
    ??? GET /api/webcrawl/dataset/{datasetId}/jobs
        ??? View previous jobs
```

---

## ?? Integration Examples

### JavaScript Fetch
```javascript
// Get job status
const response = await fetch('/api/webcrawl/job/{jobId}', {
  headers: { 'Authorization': 'Bearer TOKEN' }
});
const job = await response.json();
```

### Axios
```javascript
import axios from 'axios';

const job = await axios.get('/api/webcrawl/job/{jobId}', {
  headers: { 'Authorization': 'Bearer TOKEN' }
});
```

### Python Requests
```python
import requests

response = requests.get(
    'https://api.example.com/api/webcrawl/job/{jobId}',
    headers={'Authorization': 'Bearer TOKEN'}
)
job = response.json()
```

### C# HttpClient
```csharp
using (var client = new HttpClient())
{
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", token);
    
    var response = await client.GetAsync(
        "https://api.example.com/api/webcrawl/job/{jobId}"
    );
    var job = await response.Content.ReadAsAsync<WebCrawlJobStatusDto>();
}
```

---

## ?? Endpoint Checklist

### Before Using Endpoints

- [ ] Have API authentication token ready
- [ ] Know user's dataset ID
- [ ] Know user's dataset has `Pages_Datasets` permission
- [ ] For crawl submission, ensure `Pages_Datasets_Edit` permission
- [ ] Have network access to API server

### Common Mistakes to Avoid

? **Wrong:** `GET /api/webcrawl/job?id=550e8400...`  
? **Correct:** `GET /api/webcrawl/job/550e8400...`

? **Wrong:** `GET /api/webcrawl/jobs/{datasetId}`  
? **Correct:** `GET /api/webcrawl/dataset/{datasetId}/jobs`

? **Wrong:** `GET /api/webcrawl/pages/{jobId}`  
? **Correct:** `GET /api/webcrawl/job/{jobId}/pages`

---

## ?? Complete Endpoint List

### All 6 Endpoints in One Table

| # | Method | Endpoint | Permission | Returns |
|---|--------|----------|-----------|---------|
| 1 | POST | `/api/webcrawl/crawl` | `Pages_Datasets_Edit` | CrawlWebsiteResponse |
| 2 | GET | `/api/webcrawl/job/{jobId}` | `Pages_Datasets` | WebCrawlJobStatusDto |
| 3 | GET | `/api/webcrawl/job/{jobId}/pages` | `Pages_Datasets` | List<WebCrawlPageAuditDto> |
| 4 | GET | `/api/webcrawl/dataset/{datasetId}/jobs` | `Pages_Datasets` | List<WebCrawlJobStatusDto> |
| 5 | GET | `/api/webcrawl/configuration/{datasetId}` | `Pages_Datasets` | WebChatAgentConfiguration |
| 6 | PUT | `/api/webcrawl/configuration/{datasetId}` | `Pages_Datasets_Edit` | (204 No Content) |

---

## ?? Production URLs

Replace `https://api.example.com` with your actual server:

- **Development:** `https://localhost:44302/api/webcrawl/...`
- **Staging:** `https://staging-api.example.com/api/webcrawl/...`
- **Production:** `https://api.example.com/api/webcrawl/...`

---

## ?? Endpoint Documentation References

For detailed information on each endpoint, see:

- **Complete API Guide:** `WEBCRAWL_JOB_STATUS_TRACKING_API.md`
- **Quick Reference:** `WEBCRAWL_JOB_STATUS_TRACKING_QUICK_REF.md`
- **Implementation Details:** `WEBCRAWL_JOB_STATUS_TRACKING_IMPLEMENTATION.md`

---

## ? Summary

**3 New Endpoints Added:**
1. `GET /api/webcrawl/job/{jobId}` - Get job status
2. `GET /api/webcrawl/job/{jobId}/pages` - Get page details  
3. `GET /api/webcrawl/dataset/{datasetId}/jobs` - Get recent jobs

**Ready to use!** Start with endpoint #1 to submit a job, then use #2 to monitor it.
