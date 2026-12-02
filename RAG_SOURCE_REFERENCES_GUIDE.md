# RAG Source References Guide

## Overview

The WebChat agent now returns **source references** along with AI responses, allowing users to verify information and access original sources. This is critical for:

- **Transparency** - Users know where information came from
- **Verification** - Easy fact-checking against original sources
- **Credibility** - Links to authoritative sources
- **Follow-up** - Users can read full context on the source page

---

## What's New

### SourceReferenceDto

Each reference includes:

```csharp
public class SourceReferenceDto
{
    public string Source { get; set; }           // URL or path
    public string SourceType { get; set; }       // WebCrawl, Manual, FAQ
    public string ChunkText { get; set; }        // The actual text used
    public float SimilarityScore { get; set; }   // How relevant (0-1)
    public string SourceTitle { get; set; }      // Human-readable title
}
```

### WebChatAgentResponseDto Update

```csharp
public class WebChatAgentResponseDto : AgentResponseDto
{
    public string MessageText { get; set; }                      // AI response
    public List<SourceReferenceDto> SourceReferences { get; set; } // NEW!
    public bool HasData { get; set; }
    public List<string> SuggestedFollowUps { get; set; }
    // ... other properties
}
```

---

## API Response Example

### Request
```json
POST /api/chat/execute
{
  "agentType": "WebChat",
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "userPrompt": "What are your product warranties?"
}
```

### Response
```json
{
  "success": true,
  "agentType": "WebChat",
  "messageText": "Our products come with a 10-year structural warranty covering defects in materials and workmanship. The warranty includes both parts and labor for residential customers. Commercial warranties are typically 5 years but can be extended.",
  "hasData": true,
  "sourceReferences": [
    {
      "source": "https://www.windowworld.com/warranties",
      "sourceType": "WebCrawl",
      "sourceTitle": "Warranties",
      "chunkText": "Window World products include a 10-year structural warranty on residential applications and 5-year on commercial applications.",
      "similarityScore": 0.92
    },
    {
      "source": "https://www.windowworld.com/products/replacement-windows",
      "sourceType": "WebCrawl",
      "sourceTitle": "Replacement Windows",
      "chunkText": "All our replacement windows come with industry-leading warranties covering defects in materials and workmanship.",
      "similarityScore": 0.87
    },
    {
      "source": "Manual Entry",
      "sourceType": "Manual",
      "sourceTitle": "Manually Added",
      "chunkText": "Premium warranty packages available for extended coverage including installation and labor.",
      "similarityScore": 0.81
    }
  ],
  "suggestedFollowUps": [
    "Tell me more about this",
    "How does this apply to my data?",
    "What are the next steps?"
  ]
}
```

---

## Frontend Integration Examples

### React Component Example

```typescript
interface SourceReference {
  source: string;
  sourceType: 'WebCrawl' | 'Manual' | 'FAQ';
  sourceTitle: string;
  chunkText: string;
  similarityScore: number;
}

interface ChatResponse {
  messageText: string;
  sourceReferences: SourceReference[];
}

function ChatMessage({ response }: { response: ChatResponse }) {
  return (
    <div className="chat-response">
      <div className="ai-message">
        <p>{response.messageText}</p>
      </div>

      {response.sourceReferences.length > 0 && (
        <div className="sources-section">
          <h4>?? Sources Referenced</h4>
          <ul className="sources-list">
            {response.sourceReferences.map((ref, idx) => (
              <li key={idx} className={`source-${ref.sourceType.toLowerCase()}`}>
                <div className="source-header">
                  <strong>{ref.sourceTitle}</strong>
                  <span className="relevance">
                    {(ref.similarityScore * 100).toFixed(0)}% relevant
                  </span>
                </div>
                <p className="source-excerpt">{ref.chunkText}</p>
                {ref.source.startsWith('http') && (
                  <a href={ref.source} target="_blank" rel="noopener noreferrer">
                    View Full Article ?
                  </a>
                )}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
```

### Angular Component Example

```typescript
export class ChatResponseComponent {
  @Input() response: WebChatAgentResponseDto;

  getSourceIcon(sourceType: string): string {
    return {
      'WebCrawl': '??',
      'Manual': '??',
      'FAQ': '?'
    }[sourceType] || '??';
  }

  isValidUrl(source: string): boolean {
    return source?.startsWith('http');
  }
}
```

HTML Template:
```html
<div class="chat-response">
  <div class="ai-message">{{ response.messageText }}</div>

  <div class="sources" *ngIf="response.sourceReferences?.length">
    <h4>?? Sources</h4>
    <div class="source-item" *ngFor="let ref of response.sourceReferences">
      <div class="source-header">
        <span class="icon">{{ getSourceIcon(ref.sourceType) }}</span>
        <strong>{{ ref.sourceTitle }}</strong>
        <span class="relevance">({{ (ref.similarityScore * 100) | number: '0.0' }}%)</span>
      </div>
      <p class="excerpt">{{ ref.chunkText }}</p>
      <a *ngIf="isValidUrl(ref.source)" 
         [href]="ref.source" 
         target="_blank">
        View Original ?
      </a>
    </div>
  </div>
</div>
```

---

## CSS Styling Example

```css
.sources-section {
  margin-top: 1.5rem;
  padding: 1rem;
  background: #f5f5f5;
  border-left: 4px solid #007bff;
  border-radius: 4px;
}

.sources-list {
  list-style: none;
  padding: 0;
  margin: 0;
}

.source-item {
  padding: 1rem;
  margin-bottom: 0.5rem;
  background: white;
  border: 1px solid #ddd;
  border-radius: 4px;
}

.source-header {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}

.source-header strong {
  flex: 1;
  color: #333;
}

.relevance {
  font-size: 0.85rem;
  color: #666;
  background: #efefef;
  padding: 0.25rem 0.5rem;
  border-radius: 3px;
}

.source-excerpt {
  margin: 0.5rem 0;
  color: #555;
  font-size: 0.9rem;
  line-height: 1.4;
}

.source-item a {
  display: inline-block;
  color: #007bff;
  text-decoration: none;
  font-size: 0.9rem;
  margin-top: 0.5rem;
}

.source-item a:hover {
  text-decoration: underline;
}

/* Source type styling */
.source-webcrawl {
  border-left-color: #17a2b8;
}

.source-manual {
  border-left-color: #ffc107;
}

.source-faq {
  border-left-color: #28a745;
}
```

---

## Data Flow

```
User Query
    ?
FindSimilarChunksAsync()
    ?
Returns: List<KnowledgeChunkDto> with:
  - ChunkText
  - Source (URL/path)
  - SourceType
  - DatasetId
    ?
BuildSourceReferences()
    ?
Extracts:
  - SourceTitle from URL
  - Formats reference data
    ?
WebChatAgentResponseDto
    ?
API Response to Client
    ?
UI displays sources with links
```

---

## Source Title Extraction

The `ExtractSourceTitle()` method automatically converts URLs to readable titles:

| URL | Title |
|-----|-------|
| `https://example.com/product-warranty` | Product Warranty |
| `https://example.com/faq` | FAQ |
| `https://example.com/products/replacement-windows` | Products / Replacement Windows |
| `Manual Entry` | Manually Added |
| `FAQ_001_Warranty` | FAQ 001 Warranty |

---

## Database Considerations

The `Source` column in `KnowledgeChunks` is crucial:

```sql
-- Verify Source column exists
SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'KnowledgeChunks' AND COLUMN_NAME = 'Source';

-- Check for indexes on Source
SELECT * FROM sys.indexes 
WHERE object_id = OBJECT_ID('KnowledgeChunks') 
AND name LIKE '%Source%';
```

---

## Best Practices

### For Users (Frontend Display)
1. **Always show sources** - Builds trust and credibility
2. **Make URLs clickable** - Let users verify information
3. **Show relevance scores** - Help users understand confidence
4. **Group by type** - WebCrawl, Manual, FAQ - visually distinct
5. **Truncate long chunks** - Use "Read more" for excerpts

### For Developers
1. **Validate URLs** - Some sources may be paths, not URLs
2. **Handle null sources** - Gracefully fallback to "Unknown Source"
3. **Cache source titles** - Avoid re-parsing URLs
4. **Track source usage** - Analyze which sources are referenced most
5. **Refresh stale sources** - Re-crawl URLs periodically

### For Quality Assurance
1. **Verify accuracy** - Check that sources actually support the AI response
2. **Flag inconsistencies** - If AI response contradicts source
3. **Test edge cases** - URLs with special characters, very long chunks
4. **Monitor relevance** - Ensure similarity scores are meaningful

---

## Common Issues & Solutions

### Issue: Source is NULL
**Cause:** Manually added chunks without Source value
**Solution:** Update UI to show "Manually Added" instead

### Issue: URLs not clickable
**Cause:** Checking if starts with "http" failed
**Solution:** Use URL validation library, handle edge cases

### Issue: Source Title too long
**Cause:** Very deep URLs with many segments
**Solution:** Truncate at reasonable length, add ellipsis

### Issue: Special characters in URL titles
**Cause:** URL encoding not decoded
**Solution:** Use `HttpUtility.UrlDecode()` or equivalent

---

## Testing Recommendations

```csharp
[Test]
public async Task ChatResponse_IncludesSourceReferences()
{
    // Arrange
    var dataset = GetTestDataset();
    var userPrompt = "What products do you offer?";

    // Act
    var response = await _executor.ExecuteAsync(dataset, userPrompt);

    // Assert
    Assert.IsTrue(response.Success);
    Assert.IsNotEmpty(response.SourceReferences);
    Assert.IsNotNull(response.SourceReferences[0].Source);
    Assert.IsNotNull(response.SourceReferences[0].SourceTitle);
}

[Test]
public void SourceTitle_ExtractedCorrectly()
{
    // Arrange
    var url = "https://example.com/products/replacement-windows";
    var sourceType = KnowledgeSourceType.WebCrawl;

    // Act
    var title = ExtractSourceTitle(url, sourceType);

    // Assert
    Assert.Contains("Windows", title);
}
```

---

## Future Enhancements

1. **Similarity Scores** - Return confidence metric for each source
2. **Chunk Highlighting** - Highlight which parts of response come from which sources
3. **Source Attribution** - Inline citations (e.g., "[1]", "[2]")
4. **Related Sources** - Suggest other relevant chunks from same source
5. **Source Analytics** - Track which sources are most helpful
6. **Source Verification** - Re-check sources are still valid
7. **Multi-language Support** - Translate source titles
8. **Source Clustering** - Group similar sources together

---

## Summary

? **Source references** now included in all RAG responses  
? **Three source types** supported: WebCrawl, Manual, FAQ  
? **Human-readable titles** extracted from URLs automatically  
? **Clickable links** for easy verification  
? **Complete transparency** into what AI based its response on  
? **Easy frontend integration** with provided examples  

Users can now confidently verify AI responses against original sources!
