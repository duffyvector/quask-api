# WebChat Web Crawler - Quick Start (5 Minutes)

## ? What You Get

- Website crawler that extracts text content
- Automatic text chunking with overlap for better context
- Knowledge base creation from web pages
- Integration with WebChat for RAG-powered responses
- Full API for configuration and monitoring

## ?? Quick Setup

### 1. Create a WebChat Dataset

```json
POST /api/services/app/datasets/create

{
  "name": "Company Knowledge Base",
  "agentType": "WebChat",
  "systemPrompt": "You are a helpful support assistant. Answer questions based on the knowledge provided.",
  "aiEndPoint": "anthropic",
  "connectionType": "web"
}
```

### 2. Configure Crawling

```json
PUT /api/webcrawl/configuration/{datasetId}

{
  "web": {
    "baseUrl": "https://example.com",
    "allowedHosts": ["example.com"],
    "maxPages": 50,
    "maxDepth": 2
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

### 3. Start Crawling

```json
POST /api/webcrawl/crawl

{
  "datasetId": "{datasetId}",
  "clearExistingChunks": false,
  "calculateEmbeddingsAfter": true
}
```

### 4. Use in WebChat

```json
POST /api/services/app/datasets/executeAgent

{
  "datasetId": "{datasetId}",
  "prompt": "How do I get started?"
}
```

Response will include context from your crawled website!

---

## ?? What Happens Behind The Scenes

```
Website Pages
    ?
HTML Parsing (removes scripts, styles, nav)
    ?
Text Extraction
    ?
Chunking (with overlap for context)
    ?
Knowledge Chunks Stored
    ?
Embeddings Calculated
    ?
Ready for RAG + Claude!
```

---

## ?? Configuration Explained

### Web Config
- `baseUrl`: Where to start crawling
- `maxPages`: Stop after X pages (100 is good)
- `maxDepth`: How deep to follow links (2-3 recommended)
- `allowedHosts`: Which domains to include
- `denyPatterns`: Regex to skip (e.g., `.*admin.*`)

### Chunking Config
- `maxChars`: Size of each chunk (1000 is typical)
- `overlapChars`: Overlap between chunks (100-200 is good)

### Retrieval Config
- `topK`: How many chunks to use for RAG (5 is default)

---

## ?? Real-World Example

**Setup:**
```
Website: https://docs.example.com
Content: API docs, guides, FAQs
Goal: Support chatbot
```

**Configuration:**
```json
{
  "web": {
    "baseUrl": "https://docs.example.com",
    "allowedHosts": ["docs.example.com"],
    "denyPatterns": [".*admin.*", ".*login.*", ".*search.*"],
    "maxPages": 200,
    "maxDepth": 3
  }
}
```

**Result:**
- ? Crawls 200 pages of documentation
- ? Extracts ~3000-5000 chunks
- ? Calculates embeddings for all
- ? User asks: "How do I authenticate?"
- ? System finds relevant docs
- ? Claude answers with exact info

---

## ?? Use Cases

### 1. Help Center / Support
Crawl your help docs, enable users to ask questions naturally

### 2. Product Documentation
Make your API docs searchable and conversational

### 3. Internal Knowledge Base
Crawl wikis, docs, FAQs for employee self-service

### 4. Company Website
Index public pages for conversational browsing

---

## ? Performance

| Task | Time |
|------|------|
| Crawl 50 pages | ~30-60 seconds |
| Create chunks | Included above |
| Calculate embeddings | ~1-2 minutes (parallel) |
| Total | 2-3 minutes |

Results depend on:
- Page sizes (text extraction time)
- Network speed (page download)
- Number of pages

---

## ??? Troubleshooting

### No pages crawled
? Check `baseUrl` and `allowedHosts`

### Wrong content extracted
? Adjust `denyPatterns` to exclude nav/footer

### Too many chunks
? Increase `maxChars` (e.g., 2000)

### Chunks missing context
? Increase `overlapChars` (e.g., 200)

---

## ?? API Reference

### Crawl
```
POST /api/webcrawl/crawl
Authorization: Required
Body: { datasetId, clearExistingChunks?, calculateEmbeddingsAfter? }
Returns: { success, pagesCrawled, chunksCreated, warnings, duration, ... }
```

### Get Config
```
GET /api/webcrawl/configuration/{datasetId}
Authorization: Required
Returns: { web, chunking, retrieval }
```

### Update Config
```
PUT /api/webcrawl/configuration/{datasetId}
Authorization: Required  
Body: { web, chunking, retrieval }
Returns: 200 OK
```

---

## ?? Next Steps

1. ? Create your WebChat dataset
2. ? Point to your website
3. ? Configure & crawl
4. ? Test in chat interface
5. ? Monitor performance

---

## ?? Tips

- **Start small**: Test with 10-20 pages first
- **Monitor**: Watch the crawl response for warnings
- **Iterate**: Adjust config based on results
- **Clean**: Use `clearExistingChunks` when recrawling
- **Auto-embeddings**: Set `calculateEmbeddingsAfter: true`

---

**Done! Your website is now a knowledge base for intelligent chat!** ??

Full guide: See `WEBCHAT_WEB_CRAWLER_API_COMPLETE_GUIDE.md`
