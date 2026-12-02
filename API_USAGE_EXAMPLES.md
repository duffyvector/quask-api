# Knowledge Chunks API - Usage Examples

## Postman Collection Examples

### Example 1: Simple Text Upload

**Request**
```
Method: POST
URL: https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
Authorization: Bearer {access_token}
Content-Type: application/json

Body:
{
  "datasetId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "textContent": "# Product Features\n\n## Advanced Analytics\nOur platform provides real-time analytics with deep insights into user behavior...",
  "source": "Product Guide 2024"
}
```

**Response (200 OK)**
```json
{
  "success": true,
  "chunksCreated": 3,
  "message": "Successfully created 3 knowledge chunks from the provided text. Embeddings calculated for 3 chunks.",
  "errors": [],
  "embeddingResult": {
    "success": true,
    "totalProcessed": 3,
    "successCount": 3,
    "failureCount": 0,
    "message": "Embedding calculation completed. Processed: 3, Successful: 3, Failed: 0"
  },
  "duration": "00:00:08.2345678"
}
```

### Example 2: Large Documentation with Custom Chunking

**Request**
```
Method: POST
URL: https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
Authorization: Bearer {access_token}
Content-Type: application/json

Body:
{
  "datasetId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "textContent": "[Very large documentation text - 5MB]...",
  "source": "Technical API Documentation v3.0",
  "calculateEmbeddingsAfter": true,
  "customChunking": {
    "maxChars": 2000,
    "overlapChars": 200
  }
}
```

**Response (200 OK)**
```json
{
  "success": true,
  "chunksCreated": 2847,
  "message": "Successfully created 2847 knowledge chunks from the provided text. Embeddings calculated for 2847 chunks.",
  "errors": [],
  "embeddingResult": {
    "success": true,
    "totalProcessed": 2847,
    "successCount": 2847,
    "failureCount": 0,
    "message": "Embedding calculation completed. Processed: 2847, Successful: 2847, Failed: 0"
  },
  "duration": "00:04:32.5678901"
}
```

### Example 3: Skip Embedding Calculation

**Request**
```
Method: POST
URL: https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
Authorization: Bearer {access_token}
Content-Type: application/json

Body:
{
  "datasetId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "textContent": "Short FAQ content...",
  "source": "FAQ Database",
  "calculateEmbeddingsAfter": false
}
```

**Response (200 OK)**
```json
{
  "success": true,
  "chunksCreated": 12,
  "message": "Successfully created 12 knowledge chunks from the provided text.",
  "errors": [],
  "embeddingResult": null,
  "duration": "00:00:0.8765432"
}
```

### Example 4: With Partial Failures

**Request**
```
Method: POST
URL: https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
Authorization: Bearer {access_token}
Content-Type: application/json

Body:
{
  "datasetId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "textContent": "[Large text]...",
  "calculateEmbeddingsAfter": true
}
```

**Response (200 OK - Partial Success)**
```json
{
  "success": false,
  "chunksCreated": 45,
  "message": "Chunks created but embedding calculation failed: OpenAI API rate limit exceeded",
  "errors": [
    "Chunks created but embedding calculation failed: OpenAI API rate limit exceeded"
  ],
  "embeddingResult": {
    "success": false,
    "totalProcessed": 0,
    "successCount": 0,
    "failureCount": 0,
    "message": "Rate limit exceeded. Please retry after 60 seconds."
  },
  "duration": "00:00:15.1234567"
}
```

### Example 5: Error - Dataset Not Found

**Request**
```
Method: POST
URL: https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
Authorization: Bearer {access_token}
Content-Type: application/json

Body:
{
  "datasetId": "00000000-0000-0000-0000-000000000000",
  "textContent": "Some text..."
}
```

**Response (200 OK - Error Response)**
```json
{
  "success": false,
  "chunksCreated": 0,
  "message": "Dataset not found.",
  "errors": [
    "Dataset not found."
  ],
  "embeddingResult": null,
  "duration": "00:00:0.0234567"
}
```

### Example 6: Error - Empty Text

**Request**
```
Method: POST
URL: https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks
Authorization: Bearer {access_token}
Content-Type: application/json

Body:
{
  "datasetId": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "textContent": ""
}
```

**Response (400 Bad Request or 200 with error)**
```json
{
  "success": false,
  "chunksCreated": 0,
  "message": "Text content cannot be empty.",
  "errors": [
    "Text content cannot be empty."
  ],
  "embeddingResult": null,
  "duration": "00:00:0.0123456"
}
```

## PowerShell Script Example

```powershell
# Configuration
$apiUrl = "https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks"
$accessToken = "your-access-token"
$datasetId = "f47ac10b-58cc-4372-a567-0e02b2c3d479"

# Read text from file
$textContent = Get-Content -Path "C:\docs\large-documentation.txt" -Raw

# Prepare request
$headers = @{
    "Authorization" = "Bearer $accessToken"
    "Content-Type" = "application/json"
}

$body = @{
    datasetId = $datasetId
    textContent = $textContent
    source = "Documentation Import $(Get-Date -Format 'yyyy-MM-dd')"
    calculateEmbeddingsAfter = $true
} | ConvertTo-Json -Depth 10

# Send request
$response = Invoke-WebRequest -Uri $apiUrl -Method Post -Headers $headers -Body $body

# Parse response
$result = $response.Content | ConvertFrom-Json

# Display results
Write-Host "Success: $($result.success)"
Write-Host "Chunks Created: $($result.chunksCreated)"
Write-Host "Message: $($result.message)"
Write-Host "Duration: $($result.duration)"

if ($result.errors.Count -gt 0) {
    Write-Host "Errors:"
    $result.errors | ForEach-Object { Write-Host "  - $_" }
}
```

## Node.js/JavaScript Example

```javascript
const axios = require('axios');

async function uploadTextAsChunks() {
    const apiUrl = 'https://your-api.com/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks';
    const accessToken = 'your-access-token';
    const datasetId = 'f47ac10b-58cc-4372-a567-0e02b2c3d479';
    
    // Read large text file
    const fs = require('fs').promises;
    const textContent = await fs.readFile('./large-doc.txt', 'utf-8');
    
    const requestBody = {
        datasetId: datasetId,
        textContent: textContent,
        source: `Documentation Import ${new Date().toISOString()}`,
        calculateEmbeddingsAfter: true,
        customChunking: {
            maxChars: 1500,
            overlapChars: 150
        }
    };
    
    try {
        const response = await axios.post(apiUrl, requestBody, {
            headers: {
                'Authorization': `Bearer ${accessToken}`,
                'Content-Type': 'application/json'
            }
        });
        
        const result = response.data;
        
        console.log(`Success: ${result.success}`);
        console.log(`Chunks Created: ${result.chunksCreated}`);
        console.log(`Message: ${result.message}`);
        console.log(`Duration: ${result.duration}`);
        
        if (result.errors.length > 0) {
            console.log('Errors:');
            result.errors.forEach(err => console.log(`  - ${err}`));
        }
        
        return result;
    } catch (error) {
        console.error('Error:', error.response?.data || error.message);
        throw error;
    }
}

uploadTextAsChunks();
```

## Python Example

```python
import requests
import json
from datetime import datetime

def upload_text_as_chunks(api_url, access_token, dataset_id, text_file_path):
    """Upload large text file as knowledge chunks via API"""
    
    endpoint = f"{api_url}/api/services/app/knowledgeChunks/AddTextAsKnowledgeChunks"
    
    # Read text file
    with open(text_file_path, 'r', encoding='utf-8') as f:
        text_content = f.read()
    
    # Prepare request
    headers = {
        'Authorization': f'Bearer {access_token}',
        'Content-Type': 'application/json'
    }
    
    payload = {
        'datasetId': dataset_id,
        'textContent': text_content,
        'source': f'Documentation Import {datetime.now().isoformat()}',
        'calculateEmbeddingsAfter': True,
        'customChunking': {
            'maxChars': 1500,
            'overlapChars': 150
        }
    }
    
    try:
        response = requests.post(endpoint, json=payload, headers=headers)
        response.raise_for_status()
        
        result = response.json()
        
        print(f"Success: {result['success']}")
        print(f"Chunks Created: {result['chunksCreated']}")
        print(f"Message: {result['message']}")
        print(f"Duration: {result['duration']}")
        
        if result['errors']:
            print("Errors:")
            for error in result['errors']:
                print(f"  - {error}")
        
        return result
        
    except requests.exceptions.RequestException as e:
        print(f"Error: {e}")
        raise

# Usage
upload_text_as_chunks(
    api_url='https://your-api.com',
    access_token='your-access-token',
    dataset_id='f47ac10b-58cc-4372-a567-0e02b2c3d479',
    text_file_path='./large-documentation.txt'
)
```

## Response Codes

| Code | Meaning | Notes |
|------|---------|-------|
| 200 | OK | Request processed (check success flag) |
| 400 | Bad Request | Invalid parameters or missing required fields |
| 401 | Unauthorized | Invalid or missing access token |
| 403 | Forbidden | Insufficient permissions |
| 500 | Server Error | Internal server error |

## Rate Limiting

- No specific rate limits documented
- Respects general API rate limiting
- Large texts may take time to process
- Embedding calculation respects embedding service limits

## Timeout Considerations

- Default HTTP timeout: Usually 30 seconds
- Large uploads may need increased timeouts
- Embedding calculation is async within the request
- Consider implementing polling for very large documents (>100MB)

## Chunking Algorithm

The text is chunked by:
1. Splitting on paragraph boundaries (\n\n)
2. For long paragraphs, splitting on sentence boundaries
3. Applying overlap between chunks
4. Estimating token counts (1 token ? 4 characters)

Result: Semantically coherent chunks with context preservation
