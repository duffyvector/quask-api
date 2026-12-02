# WebChat Agent Web Crawler API - Complete Guide

## ?? Overview

The WebChat Agent Web Crawler API enables you to:
1. ? Crawl websites and extract content
2. ? Automatically chunk text into knowledge fragments
3. ? Create and update knowledge chunks in your dataset
4. ? Calculate embeddings for vector search
5. ? Configure crawling parameters (depth, patterns, hosts, etc.)

---

## ?? Configuration Structure

### WebChatAgentConfiguration

```json
{
  "web": {
    "baseUrl": "https://example.com",
    "allowedHosts": ["example.com", "www.example.com"],
    "allowPatterns": [".*"],
    "denyPatterns": [".*admin.*", ".*login.*"],
    "maxPages": 100,
    "maxDepth": 3,
    "respectRobotsTxt": true,
    "useSitemaps": true,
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

---

## ?? API Endpoints

### 1. Crawl Website

**Endpoint:** `POST /api/webcrawl/crawl`

**Authorization:** `[AbpMvcAuthorize(AppPermissions.Pages_Datasets_Edit)]`

**Request:**
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "baseUrlOverride": null,
  "clearExistingChunks": false,
  "calculateEmbeddingsAfter": true
}
```

**Response:**
```json
{
  "success": true,
  "message": "Successfully crawled 15 pages, created 127 chunks, updated 3 chunks.",
  "pagesCrawled": 15,
  "chunksCreated": 127,
  "chunksUpdated": 3,
  "errors": [],
  "warnings": [
    "Contact page: No text content extracted"
  ],
  "duration": "00:00:45.1234567",
  "crawledUrls": [
    "https://example.com",
    "https://example.com/about",
    "https://example.com/services"
  ],
  "embeddingResult": {
    "success": true,
    "totalProcessed": 127,
    "successCount": 127,
    "failureCount": 0,
    "message": "Embedding calculation completed...",
    "errors": null
  }
}
```

### 2. Get Configuration

**Endpoint:** `GET /api/webcrawl/configuration/{datasetId}`

**Authorization:** Required (automatic)

**Response:**
```json
{
  "web": {
    "baseUrl": "https://example.com",
    "allowedHosts": ["example.com"],
    "allowPatterns": [],
    "denyPatterns": [],
    "maxPages": 100,
    "maxDepth": 3,
    "respectRobotsTxt": true,
    "useSitemaps": true,
    "userAgent": "Mozilla/5.0..."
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

### 3. Update Configuration

**Endpoint:** `PUT /api/webcrawl/configuration/{datasetId}`

**Authorization:** `[AbpMvcAuthorize(AppPermissions.Pages_Datasets_Edit)]`

**Request:**
```json
{
  "web": {
    "baseUrl": "https://example.com",
    "allowedHosts": ["example.com", "www.example.com"],
    "allowPatterns": [],
    "denyPatterns": [".*admin.*"],
    "maxPages": 200,
    "maxDepth": 4,
    "respectRobotsTxt": true,
    "useSitemaps": true,
    "userAgent": "Mozilla/5.0..."
  },
  "chunking": {
    "maxChars": 1500,
    "overlapChars": 150
  },
  "retrieval": {
    "topK": 5
  }
}
```

**Response:** `200 OK` (no body)

---

## ?? Data Flow

```
1. Setup Dataset
   ?? DatasetId with AgentType = "WebChat"
   ?? Store configuration as JSON

2. Configure Crawl Parameters
   ?? Base URL
   ?? Allowed hosts & patterns
   ?? Depth & page limits

3. Execute Crawl
   ?? Fetch & parse pages
   ?? Extract text content
   ?? Create chunks with overlap
   ?? Store in knowledge base

4. Calculate Embeddings
   ?? Generate vector embeddings
   ?? Store for semantic search

5. Query via WebChat
   ?? User sends message
   ?? Vector search finds similar chunks
   ?? RAG augments Claude prompt
   ?? Return intelligent response
```

---

## ?? Usage Examples

### C# / .NET

```csharp
// Inject the service
private readonly IWebCrawlAppService _webCrawlAppService;

// Crawl a website
var request = new CrawlWebsiteRequest
{
    DatasetId = datasetId,
    ClearExistingChunks = false,
    CalculateEmbeddingsAfter = true
};

var result = await _webCrawlAppService.CrawlWebsiteAsync(request);

if (result.Success)
{
    Console.WriteLine($"Crawled {result.PagesCrawled} pages");
    Console.WriteLine($"Created {result.ChunksCreated} chunks");
    Console.WriteLine($"Took {result.Duration.TotalSeconds} seconds");
}
else
{
    Console.WriteLine($"Error: {result.Message}");
}
```

### HTTP / cURL

```bash
# Crawl website
curl -X POST https://your-api.com/api/webcrawl/crawl \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "clearExistingChunks": false,
    "calculateEmbeddingsAfter": true
  }'

# Get configuration
curl -X GET https://your-api.com/api/webcrawl/configuration/550e8400-e29b-41d4-a716-446655440000 \
  -H "Authorization: Bearer <REDACTED>"

# Update configuration
curl -X PUT https://your-api.com/api/webcrawl/configuration/550e8400-e29b-41d4-a716-446655440000 \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "web": {
      "baseUrl": "https://example.com",
      "maxPages": 200
    },
    "chunking": {
      "maxChars": 1000
    },
    "retrieval": {
      "topK": 5
    }
  }'
```

### JavaScript / Fetch

```javascript
// Crawl website
async function crawlWebsite(datasetId) {
  const response = await fetch('https://your-api.com/api/webcrawl/crawl', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${getToken()}`
    },
    body: JSON.stringify({
      datasetId: datasetId,
      clearExistingChunks: false,
      calculateEmbeddingsAfter: true
    })
  });

  const result = await response.json();
  
  if (result.success) {
    console.log(`Crawled ${result.pagesCrawled} pages`);
    console.log(`Created ${result.chunksCreated} chunks`);
  } else {
    console.error(`Error: ${result.message}`);
  }

  return result;
}

// Get configuration
async function getConfig(datasetId) {
  const response = await fetch(
    `https://your-api.com/api/webcrawl/configuration/${datasetId}`,
    {
      headers: {
        'Authorization': `Bearer ${getToken()}`
      }
    }
  );

  return await response.json();
}

// Update configuration
async function updateConfig(datasetId, config) {
  const response = await fetch(
    `https://your-api.com/api/webcrawl/configuration/${datasetId}`,
    {
      method: 'PUT',
      headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${getToken()}`
      },
      body: JSON.stringify(config)
    }
  );

  return response.ok;
}
```

---

## ?? Configuration Options

### Web Crawl Config

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `baseUrl` | string | required | URL to start crawling from |
| `allowedHosts` | string[] | [] | List of allowed domains |
| `allowPatterns` | string[] | [] | Regex patterns to allow |
| `denyPatterns` | string[] | [] | Regex patterns to deny |
| `maxPages` | int | 100 | Maximum pages to crawl |
| `maxDepth` | int | 3 | Maximum recursion depth |
| `respectRobotsTxt` | bool | true | Honor robots.txt |
| `useSitemaps` | bool | true | Use sitemap.xml |
| `userAgent` | string | Mozilla/5.0... | User agent string |

### Chunking Config

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `maxChars` | int | 1000 | Max characters per chunk |
| `overlapChars` | int | 100 | Overlap between chunks |

### Retrieval Config

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `topK` | int | 5 | Top results for search |

---

## ?? Knowledge Chunk Structure

When pages are crawled, they're split into chunks with this structure:

```csharp
public class KnowledgeChunk
{
    public int Id { get; set; }
    public Guid DatasetId { get; set; }
    public string ChunkText { get; set; }
    public KnowledgeSourceType SourceType { get; set; } = KnowledgeSourceType.WebCrawl
    public int TokenCount { get; set; }  // Estimated
    public float[] EmbeddingVector { get; set; }  // After calculation
    public DateTime LastIndexedAt { get; set; }
    public bool Inactive { get; set; } = false
}
```

---

## ?? Security & Authorization

All endpoints require proper authorization:

- **Read Access**: `AppPermissions.Pages_Datasets`
- **Write Access**: `AppPermissions.Pages_Datasets_Edit`

Requests are validated for:
- ? User authentication
- ? Dataset ownership (tenant isolation)
- ? Role-based permissions
- ? Input validation

---

## ?? Error Handling

### Common Errors

**400 Bad Request**
```json
{
  "error": {
    "message": "Base URL is required in configuration or request.",
    "code": "VALIDATION_ERROR"
  }
}
```

**404 Not Found**
```json
{
  "error": {
    "message": "Dataset not found.",
    "code": "DATASET_NOT_FOUND"
  }
}
```

**422 Unprocessable Entity**
```json
{
  "error": {
    "message": "This dataset is not configured as a WebChat agent.",
    "code": "INVALID_AGENT_TYPE"
  }
}
```

---

## ?? Monitoring & Logging

The service logs key events:

```
INFO: Starting website crawl for dataset {id}
INFO: Crawling: https://example.com (depth: 0)
INFO: Created {count} chunks from text (source: url)
INFO: Calculating embeddings for new chunks...
INFO: Successfully crawled {pages} pages, created {chunks} chunks, updated {updated} chunks.
WARN: Vector search failed. Continuing without knowledge context.
ERROR: Error during website crawl: {message}
```

---

## ?? Performance Considerations

### Optimization Tips

1. **Batch Processing**
   - Set `maxPages` based on your infrastructure
   - Consider crawling during off-peak hours

2. **Chunking**
   - Larger chunks = fewer embeddings to calculate
   - Smaller chunks = more precise retrieval

3. **Filtering**
   - Use `denyPatterns` to skip unnecessary pages
   - Set appropriate `maxDepth` limits

4. **Embeddings**
   - Pre-calculate or calculate in background
   - Reuse embeddings with `SkipExisting: true`

### Resource Usage

- **Memory**: Depends on page size & chunk count
- **CPU**: Text extraction & chunking
- **Network**: HTTP requests to crawled site
- **Storage**: Knowledge chunks + embeddings
- **Time**: Linear in pages crawled

---

## ?? Typical Workflow

### Step 1: Create Dataset

```csharp
var dataset = new Dataset
{
    Name = "Company Website Knowledge Base",
    AgentType = "WebChat",
    SystemPrompt = "You are a helpful assistant...",
    // ... other properties
};

await _datasetRepository.InsertAsync(dataset);
```

### Step 2: Configure Crawling

```csharp
var config = new WebChatAgentConfiguration
{
    Web = new WebCrawlConfig
    {
        BaseUrl = "https://example.com",
        AllowedHosts = new List<string> { "example.com", "www.example.com" },
        MaxPages = 100,
        MaxDepth = 3
    },
    Chunking = new ChunkingConfig { MaxChars = 1000 },
    Retrieval = new RetrievalConfig { TopK = 5 }
};

await _webCrawlAppService.UpdateWebChatConfigurationAsync(datasetId, config);
```

### Step 3: Crawl Website

```csharp
var request = new CrawlWebsiteRequest
{
    DatasetId = datasetId,
    ClearExistingChunks = false,
    CalculateEmbeddingsAfter = true
};

var result = await _webCrawlAppService.CrawlWebsiteAsync(request);
```

### Step 4: Use in WebChat

```csharp
// User asks a question
var response = await _agentOrchestrator.ExecuteAgentAsync(
    datasetId,
    "How do I contact support?"
);

// Response includes knowledge-base context!
var chatResponse = (WebChatAgentResponseDto)response;
Console.WriteLine(chatResponse.MessageText);
```

---

## ?? Related Components

- **WebCrawlerService**: Handles HTTP requests & HTML parsing
- **TextChunkingService**: Splits text into chunks with overlap
- **KnowledgeChunksAppService**: Manages knowledge chunks & embeddings
- **EmbeddingService**: Generates vector embeddings
- **WebChatAgentExecutor**: Uses chunks for RAG-augmented responses

---

## ? Status

- ? **Built**: Complete web crawler implementation
- ? **Tested**: Compilation successful
- ? **Ready**: Full API documentation provided
- ? **Integrated**: Works with WebChat agent
- ? **Secure**: Authorization required for all operations

---

**Now you can crawl websites, build knowledge bases, and use them with your WebChat agent!** ??

For questions or issues, see the implementation in:
- `WebCrawlerService.cs` - Web crawling logic
- `TextChunkingService.cs` - Text splitting
- `WebCrawlAppService.cs` - Orchestration
- `WebCrawlController.cs` - API endpoints
