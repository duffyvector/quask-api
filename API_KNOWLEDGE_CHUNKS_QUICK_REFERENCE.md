# Quick Reference: Add Knowledge Chunks via API

## Endpoint

```
POST /api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
```

## Basic Usage

### Minimal Request
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "textContent": "Your large text content here..."
}
```

**Defaults:**
- `source`: "Manual Entry"
- `calculateEmbeddingsAfter`: true
- Chunking uses dataset configuration

### Full Request with Options
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "textContent": "Your text here...",
  "source": "Product Guide Q1 2024",
  "calculateEmbeddingsAfter": true,
  "customChunking": {
    "maxChars": 1500,
    "overlapChars": 150
  }
}
```

## Response Structure

```json
{
  "success": true|false,
  "chunksCreated": number,
  "message": "string",
  "errors": ["string"],
  "embeddingResult": {
    "success": true|false,
    "totalProcessed": number,
    "successCount": number,
    "failureCount": number,
    "message": "string",
    "errors": ["string"]
  },
  "duration": "HH:MM:SS.ffffff"
}
```

## cURL Example

```bash
curl -X POST \
  'https://yourapi.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks' \
  -H 'Authorization: Bearer <REDACTED>' \
  -H 'Content-Type: application/json' \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "textContent": "Lorem ipsum dolor sit amet... [large text]",
    "source": "API Documentation",
    "calculateEmbeddingsAfter": true
  }'
```

## C# Client Example

```csharp
var client = new HttpClient();
client.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", accessToken);

var request = new
{
    datasetId = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
    textContent = largeTextContent,
    source = "API Documentation",
    calculateEmbeddingsAfter = true,
    customChunking = new
    {
        maxChars = 1500,
        overlapChars = 150
    }
};

var json = JsonSerializer.Serialize(request);
var content = new StringContent(json, Encoding.UTF8, "application/json");

var response = await client.PostAsync(
    "/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks",
    content);

var result = await response.Content.ReadAsAsync<AddTextAsKnowledgeChunksResponse>();
```

## JavaScript/TypeScript Example

```typescript
const response = await fetch('/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks', {
  method: 'POST',
  headers: {
    'Authorization': `Bearer ${accessToken}`,
    'Content-Type': 'application/json'
  },
  body: JSON.stringify({
    datasetId: '550e8400-e29b-41d4-a716-446655440000',
    textContent: largeTextContent,
    source: 'API Documentation',
    calculateEmbeddingsAfter: true,
    customChunking: {
      maxChars: 1500,
      overlapChars: 150
    }
  })
});

const result = await response.json();
console.log(`Created ${result.chunksCreated} chunks`);
```

## Parameters Explained

### `datasetId` (Required)
- Type: GUID (string format)
- The target dataset for the knowledge chunks
- Example: "550e8400-e29b-41d4-a716-446655440000"

### `textContent` (Required)
- Type: string
- The raw text content to be chunked
- Can be very large (supports API size limits)
- Will be automatically cleaned and chunked

### `source` (Optional)
- Type: string
- Identifier for the content origin
- Default: "Manual Entry"
- Examples: "Product Guide", "FAQ Document", "User Manual v2.0"
- Max length: 2000 characters

### `calculateEmbeddingsAfter` (Optional)
- Type: boolean
- Default: true
- Whether to generate embeddings immediately
- Set to false to create chunks only without embeddings

### `customChunking` (Optional)
- Type: object
- Overrides dataset's chunking configuration for this request

#### `customChunking.maxChars`
- Type: integer (optional)
- Maximum characters per chunk
- Default from dataset configuration if not specified
- Typical range: 500-2000

#### `customChunking.overlapChars`
- Type: integer (optional)
- Overlap characters between chunks for context preservation
- Default from dataset configuration if not specified
- Typical range: 50-200

## Success Criteria

A successful response has:
- `success`: true
- `chunksCreated`: > 0
- `errors`: [] (empty or minimal)

## Common Error Scenarios

### Dataset Not Found
```json
{
  "success": false,
  "chunksCreated": 0,
  "message": "Dataset not found.",
  "errors": ["Dataset not found."]
}
```

### Empty Text Content
```json
{
  "success": false,
  "chunksCreated": 0,
  "message": "Text content cannot be empty.",
  "errors": ["Text content cannot be empty."]
}
```

### Partial Failure
```json
{
  "success": false,
  "chunksCreated": 8,
  "message": "Chunks created but embedding calculation failed: Connection timeout",
  "errors": ["Chunks created but embedding calculation failed: Connection timeout"]
}
```

## Performance Considerations

- Large text (> 10MB): May take 1-5 minutes
- Embedding calculation adds ~2-3 seconds per chunk
- Set `calculateEmbeddingsAfter` to false for immediate creation if needed
- Chunks are created synchronously within the request

## Permissions Required

- **API Permission**: `Pages_KnowledgeChunks_Create`
- User must have authorization for knowledge chunk creation

## Best Practices

1. **Validate text size**: Test with sample text first
2. **Use meaningful sources**: This helps identify content origin later
3. **Set appropriate chunking**: Balance between detail and coverage
4. **Handle responses**: Check errors array even if success is true
5. **Respect rate limits**: Add delays between bulk requests if needed
6. **Monitor embeddings**: Verify embedding calculation completed successfully

## Integration Points

- Works with existing Knowledge Chunks UI
- Chunks are searchable via vector search
- Compatible with chat and RAG functionality
- Supports multi-tenancy automatically
