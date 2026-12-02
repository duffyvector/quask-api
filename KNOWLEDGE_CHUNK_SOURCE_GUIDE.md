# Knowledge Chunk Source Column Guide

## Overview
The `Source` column in `KnowledgeChunks` tracks the origin/location of each chunk. This is essential for attribution, verification, and management.

## Source Values by Type

### WebCrawl Source Type
- **Value**: The full URL of the crawled page
- **Example**: `https://www.windowworld.com/products/replacement-windows`
- **Use**: Users can visit the original URL to verify information
- **Set by**: `WebCrawlAppService` when crawling

### FAQ Source Type
- **Value**: Document name, section title, or FAQ ID
- **Examples**: 
  - `FAQ_001_General_Questions`
  - `Help Documentation - Installation Guide`
  - `FAQ: Product Warranty`
- **Use**: Identify which FAQ document the chunk came from

### Manual Source Type
- **Value**: "Manual Entry" or custom document identifier
- **Examples**:
  - `Manual Entry`
  - `Employee Training - Q2 2025`
  - `Internal Knowledge Base - Section 3`
- **Use**: Track manually added content for maintenance

### NULL Value
- **Meaning**: Backward compatible with existing chunks that don't have a source
- **Migration**: Automatically handled by database migration

## Database Indexes
Two indexes are created for efficient querying:

1. **IX_KnowledgeChunks_Source**
   - Allows fast lookup of chunks by source URL

2. **IX_KnowledgeChunks_DatasetId_Source**
   - Optimizes queries filtering by dataset + source combination
   - Useful for: "Find all chunks from this URL in this dataset"

## Usage Examples

### In Web Crawler
```csharp
var knowledgeChunk = new KnowledgeChunk
{
    Source = page.Url,  // Set automatically from crawled page
    SourceType = KnowledgeSourceType.WebCrawl,
    ChunkText = text,
    // ... other properties
};
```

### Manual Entry from UI
```csharp
var knowledgeChunk = new KnowledgeChunk
{
    Source = "Manual Entry",  // User can customize this
    SourceType = KnowledgeSourceType.Manual,
    ChunkText = text,
    // ... other properties
};
```

### FAQ Import
```csharp
var knowledgeChunk = new KnowledgeChunk
{
    Source = $"FAQ_{faqId}_{category}",
    SourceType = KnowledgeSourceType.Faq,
    ChunkText = text,
    // ... other properties
};
```

## Querying Examples

### Find all chunks from a specific URL
```csharp
var urlChunks = await _knowledgeChunkRepository
    .GetAll()
    .Where(k => k.Source == "https://example.com/page")
    .ToListAsync();
```

### Find all chunks in dataset from specific source
```csharp
var datasetSourceChunks = await _knowledgeChunkRepository
    .GetAll()
    .Where(k => k.DatasetId == datasetId && 
                k.Source == sourceUrl)
    .ToListAsync();
```

### Find all manual entries in a dataset
```csharp
var manualChunks = await _knowledgeChunkRepository
    .GetAll()
    .Where(k => k.DatasetId == datasetId && 
                k.SourceType == KnowledgeSourceType.Manual)
    .ToListAsync();
```

### Delete all chunks from a specific URL
```csharp
var urlChunks = await _knowledgeChunkRepository
    .GetAll()
    .Where(k => k.Source == "https://example.com/old-page")
    .ToListAsync();

foreach (var chunk in urlChunks)
{
    await _knowledgeChunkRepository.DeleteAsync(chunk);
}
```

## Database Migration

The migration adds:
1. **Source column** (nvarchar(2000), nullable)
2. **IX_KnowledgeChunks_Source** index
3. **IX_KnowledgeChunks_DatasetId_Source** composite index

Run `Update-Database` in Package Manager Console to apply the migration.

## UI Display Recommendations

### Knowledge Chunk List View
Show Source as a searchable/filterable column:
```
| Chunk Text | Source | Type | Dataset | Inactive |
|-----------|--------|------|---------|----------|
| Product... | https://example.com/prod | WebCrawl | Default | No |
| How to... | Manual Entry | Manual | Default | No |
| Q: What... | FAQ_001 | FAQ | Default | No |
```

### Source Link in Details View
For WebCrawl sources, display as clickable link:
```
Source: https://example.com/products ??
```

### Filter by Source Type
Allow users to filter chunks:
- "Show only manual entries"
- "Show only web crawled chunks"
- "Show chunks from specific URL"
- "Show chunks from specific FAQ"

## Benefits

1. **Attribution**: Know exactly where each piece of information came from
2. **Verification**: Users can check the original source
3. **Management**: 
   - Update specific sources (re-crawl a URL)
   - Remove outdated information (delete chunks from old URL)
   - Identify duplicate sources
4. **Analytics**: Track which sources contribute most to the knowledge base
5. **Quality Assurance**: Validate information against original sources
