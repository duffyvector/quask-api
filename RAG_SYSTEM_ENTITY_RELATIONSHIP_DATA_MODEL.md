# RAG System: Entity-Relationship Diagram & Data Model

## 1. CORE ENTITIES ER DIAGRAM

```
??????????????????????????????
?       DATASET              ?
??????????????????????????????
? PK: Id (Guid)              ?
? Name (string)              ?
? SystemPrompt (string)      ?
? AgentType (string)         ?
? AgentConfiguration (JSON)  ?
? IsActive (bool)            ?
? TenantId (int?)            ?
? CreationTime (DateTime)    ?
??????????????????????????????
        ?
        ? 1:N (One Dataset ? Many Knowledge Chunks)
        ?
        ????????????????????????????????????????????
        ?                                          ?
        ?                                          ?
??????????????????????????????      ??????????????????????????????
?   KNOWLEDGE_CHUNK          ?      ?    CHAT_SESSION            ?
??????????????????????????????      ??????????????????????????????
? PK: Id (int)               ?      ? PK: Id (Guid)              ?
? FK: DatasetId (Guid)  ???????????? FK: DatasetId (Guid)       ?
? ChunkText (string)         ?      ? UserId (long)              ?
? ChunkIndex (int)           ?      ? LastMessageTime (DateTime?)?
? Source (string)            ?      ? IsActive (bool)            ?
? SourceType (enum)          ?      ? CreationTime (DateTime)    ?
? TokenCount (int)           ?      ? StoreId (Guid?)            ?
? LastIndexedAt (DateTime?)  ?      ? AppointmentSchedulingData  ?
? EmbeddingVector (Vector)?  ?      ?   (JSON)                   ?
? Inactive (bool)            ?      ? TenantId (int?)            ?
? TenantId (int?)            ?      ??????????????????????????????
? CreationTime (DateTime)    ?              ?
??????????????????????????????              ?
        ?                                   ?
        ?                    1:N (Session ? Messages)
        ?                                   ?
        ? ? EMBEDDING VECTOR              ?
        ?   This is the key column!   ??????????????????????????????
        ?   • 1536-dimensional         ?    CHAT_MESSAGE            ?
        ?   • Dense float array        ??????????????????????????????
        ?   • Used for similarity      ? PK: Id (Guid)              ?
        ?     search                   ? FK: SessionId (Guid)       ?
        ?   • Indexed for fast         ? UserMessage (string)       ?
        ?     retrieval                ? AgentMessage (string)      ?
        ?   • Computed by LLM          ? MessageType (enum)         ?
        ?     embedding API            ? SourceReferences (JSON)    ?
        ?                              ? CreationTime (DateTime)    ?
        ?                              ? TenantId (int?)            ?
        ?                              ??????????????????????????????
        ?
        ????????????????????????????????????????????
                        ?
                        ? Optional: Chat references
                        ? knowledge chunks for context
                        ?
                        ???? [Data linked in
                             SourceReferences JSON]
```

---

## 2. DETAILED TABLE SCHEMAS

### Dataset Table

```sql
CREATE TABLE [dbo].[Dataset] (
    [Id]                        UNIQUEIDENTIFIER PRIMARY KEY,
    [Name]                      NVARCHAR(MAX) NOT NULL,
    [SystemPrompt]              NVARCHAR(MAX) NULL,
    [AgentType]                 NVARCHAR(MAX) NOT NULL,
    [AgentConfiguration]        NVARCHAR(MAX) NULL,  -- JSON
    [IsActive]                  BIT NOT NULL DEFAULT 1,
    [TenantId]                  INT NULL,
    [CreationTime]              DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [CreatorUserId]             BIGINT NULL,
    [LastModificationTime]      DATETIME2 NULL,
    [LastModifierUserId]        BIGINT NULL,
    [IsDeleted]                 BIT NOT NULL DEFAULT 0,
    [DeletionTime]              DATETIME2 NULL,
    [DeleterUserId]             BIGINT NULL,
    
    CONSTRAINT [FK_Dataset_Tenant] 
        FOREIGN KEY ([TenantId]) 
        REFERENCES [dbo].[AbpTenant]([Id])
);

-- Example data
INSERT INTO Dataset VALUES
(
    N'GUID-123',                    -- Id
    N'Customer Knowledge Base',     -- Name
    N'You are a helpful assistant...',  -- SystemPrompt
    N'WebChat',                     -- AgentType
    N'{                             -- AgentConfiguration (JSON)
        "web": {"baseUrl": "https://example.com"},
        "chunking": {"maxChars": 1000},
        "retrieval": {"topK": 5, "threshold": 0.5}
    }',
    1,                              -- IsActive
    1,                              -- TenantId
    GETUTCDATE(),                   -- CreationTime
    ...
);
```

### KnowledgeChunk Table (THE MOST IMPORTANT TABLE)

```sql
CREATE TABLE [dbo].[KnowledgeChunk] (
    [Id]                        INT PRIMARY KEY IDENTITY(1,1),
    [DatasetId]                 UNIQUEIDENTIFIER NOT NULL,
    [ChunkText]                 NVARCHAR(MAX) NOT NULL,
    [ChunkIndex]                INT NULL,
    [Source]                    NVARCHAR(MAX) NULL,
    [SourceType]                INT NOT NULL,  -- 0=WebCrawl, 1=Manual, 2=API
    [TokenCount]                INT NULL,
    [LastIndexedAt]             DATETIME2 NULL,
    [EmbeddingVector]           VECTOR(1536) NULL,  ? KEY COLUMN ?
    [Inactive]                  BIT NOT NULL DEFAULT 0,
    [TenantId]                  INT NULL,
    [CreationTime]              DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [CreatorUserId]             BIGINT NULL,
    [LastModificationTime]      DATETIME2 NULL,
    [LastModifierUserId]        BIGINT NULL,
    [IsDeleted]                 BIT NOT NULL DEFAULT 0,
    [DeletionTime]              DATETIME2 NULL,
    [DeleterUserId]             BIGINT NULL,
    
    CONSTRAINT [PK_KnowledgeChunk] 
        PRIMARY KEY ([Id]),
    
    CONSTRAINT [FK_KnowledgeChunk_Dataset] 
        FOREIGN KEY ([DatasetId]) 
        REFERENCES [dbo].[Dataset]([Id]),
    
    CONSTRAINT [FK_KnowledgeChunk_Tenant] 
        FOREIGN KEY ([TenantId]) 
        REFERENCES [dbo].[AbpTenant]([Id])
);

-- ? CRITICAL: Add vector index for similarity search performance
CREATE INDEX [IX_KnowledgeChunk_EmbeddingVector] 
    ON [dbo].[KnowledgeChunk]([EmbeddingVector]) 
    USING VECTOR (COSINE);

-- Example row
INSERT INTO KnowledgeChunk VALUES
(
    'GUID-123',                     -- DatasetId
    'We offer professional...',     -- ChunkText
    0,                              -- ChunkIndex
    'https://example.com/services', -- Source
    0,                              -- SourceType (WebCrawl)
    45,                             -- TokenCount
    GETUTCDATE(),                   -- LastIndexedAt
    [0.0234, -0.0125, ..., -0.0456],-- EmbeddingVector (1536 dims)
    0,                              -- Inactive
    1,                              -- TenantId
    ...
);
```

### ChatSession Table

```sql
CREATE TABLE [dbo].[ChatSession] (
    [Id]                        UNIQUEIDENTIFIER PRIMARY KEY,
    [DatasetId]                 UNIQUEIDENTIFIER NOT NULL,
    [UserId]                    BIGINT NOT NULL,
    [LastMessageTime]           DATETIME2 NULL,
    [IsActive]                  BIT NOT NULL DEFAULT 1,
    [CreationTime]              DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [TenantId]                  INT NULL,
    [StoreId]                   UNIQUEIDENTIFIER NULL,  -- For appointment context
    [AppointmentSchedulingData] NVARCHAR(MAX) NULL,     -- JSON
    [CreatorUserId]             BIGINT NULL,
    [LastModificationTime]      DATETIME2 NULL,
    [LastModifierUserId]        BIGINT NULL,
    [IsDeleted]                 BIT NOT NULL DEFAULT 0,
    [DeletionTime]              DATETIME2 NULL,
    [DeleterUserId]             BIGINT NULL,
    
    CONSTRAINT [PK_ChatSession] 
        PRIMARY KEY ([Id]),
    
    CONSTRAINT [FK_ChatSession_Dataset] 
        FOREIGN KEY ([DatasetId]) 
        REFERENCES [dbo].[Dataset]([Id]),
    
    CONSTRAINT [FK_ChatSession_Tenant] 
        FOREIGN KEY ([TenantId]) 
        REFERENCES [dbo].[AbpTenant]([Id])
);
```

### ChatMessage Table

```sql
CREATE TABLE [dbo].[ChatMessage] (
    [Id]                    UNIQUEIDENTIFIER PRIMARY KEY,
    [SessionId]             UNIQUEIDENTIFIER NOT NULL,
    [UserMessage]           NVARCHAR(MAX) NULL,
    [AgentMessage]          NVARCHAR(MAX) NULL,
    [SourceReferences]      NVARCHAR(MAX) NULL,  -- JSON array
    [MessageType]           INT NULL,            -- 0=UserMessage, 1=AgentResponse
    [CreationTime]          DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [TenantId]              INT NULL,
    [CreatorUserId]         BIGINT NULL,
    [LastModificationTime]  DATETIME2 NULL,
    [LastModifierUserId]    BIGINT NULL,
    [IsDeleted]             BIT NOT NULL DEFAULT 0,
    [DeletionTime]          DATETIME2 NULL,
    [DeleterUserId]         BIGINT NULL,
    
    CONSTRAINT [PK_ChatMessage] 
        PRIMARY KEY ([Id]),
    
    CONSTRAINT [FK_ChatMessage_Session] 
        FOREIGN KEY ([SessionId]) 
        REFERENCES [dbo].[ChatSession]([Id])
);

-- Example row with SourceReferences (JSON)
INSERT INTO ChatMessage VALUES
(
    'MSG-GUID-123',                 -- Id
    'SESSION-GUID-456',             -- SessionId
    'Tell me about services',       -- UserMessage
    'We offer professional...',     -- AgentMessage
    '[                              -- SourceReferences (JSON)
        {
            "source": "https://example.com/services",
            "sourceType": "WebCrawl",
            "sourceTitle": "Services Page",
            "chunkText": "We offer..."
        },
        {
            "source": "https://example.com/warranty",
            "sourceType": "WebCrawl",
            "sourceTitle": "Warranty",
            "chunkText": "Warranty coverage..."
        }
    ]',
    1,                              -- MessageType (AgentResponse)
    GETUTCDATE(),                   -- CreationTime
    ...
);
```

---

## 3. DATA FLOW THROUGH TABLES

### Scenario: User asks "Tell me about services"

```
Step 1: Create ChatSession
???????????????????????????????????
? INSERT ChatSession              ?
???????????????????????????????????
? Id: MSG-GUID-123                ?
? DatasetId: DATASET-GUID-123     ?
? UserId: 42                       ?
? CreationTime: NOW()              ?
? IsActive: true                   ?
???????????????????????????????????
         ?
         ?
Step 2: Store User Message
???????????????????????????????????
? INSERT ChatMessage              ?
???????????????????????????????????
? Id: CHAT-MSG-001                ?
? SessionId: CHAT-SESSION-001     ?
? UserMessage: "Tell me about..." ?
? AgentMessage: NULL              ?
? SourceReferences: NULL          ?
? MessageType: 0 (User)           ?
???????????????????????????????????
         ?
         ?
Step 3: Query KnowledgeChunks (Vector Search)
???????????????????????????????????
? SELECT TOP 5 *                  ?
? FROM KnowledgeChunk             ?
? WHERE DatasetId = GUID-123      ?
?   AND EmbeddingVector            ?
?       COSINE_DISTANCE < 0.5     ?
?       (Using query embedding)   ?
? ORDER BY similarity DESC        ?
???????????????????????????????????
? Result: 5 chunks with text      ?
? • Chunk 1: "Services include..."?
? • Chunk 2: "Warranty covers..." ?
? • Chunk 3: "Installation by..." ?
? • Chunk 4: "Professional team..."
? • Chunk 5: "Customer support..." ?
???????????????????????????????????
         ?
         ?
Step 4: Generate Agent Response & Store
???????????????????????????????????
? UPDATE ChatMessage              ?
???????????????????????????????????
? Id: CHAT-MSG-001                ?
? AgentMessage: "Based on our..." ?
? SourceReferences: [             ?
?   {                             ?
?     "source": "/.../services",  ?
?     "sourceType": "WebCrawl",   ?
?     "chunkText": "Services..." ?
?   },                            ?
?   ...                           ?
? ]                               ?
? MessageType: 1 (Agent)          ?
? LastModificationTime: NOW()     ?
???????????????????????????????????
```

---

## 4. VECTOR COLUMN TECHNICAL DETAILS

### What is VECTOR(1536)?

```
Database: SQL Server / Azure SQL
Extension: Vector indexing support

Column Definition:
[EmbeddingVector] VECTOR(1536) NULL

What this means:
• Type: Vector of floating-point numbers
• Dimension: 1536 (standard for OpenAI text-embedding-3-small)
• Storage: Indexed for fast similarity search
• Values: Each element is a float between -1 and 1
• Size: ~6KB per chunk (1536 × 4 bytes)

Sample vector (truncated):
[0.0234, -0.0125, 0.0891, 0.0456, ..., -0.0456]
???????  ????????  ????????  ????????      ????????
  Dim 0   Dim 1    Dim 2    Dim 3  ...   Dim 1535

Total: 1536 dimensions
```

### Vector Index for Performance

```sql
-- Create index on embedding column
CREATE INDEX [IX_KnowledgeChunk_Embedding] 
    ON [dbo].[KnowledgeChunk]([EmbeddingVector]) 
    USING VECTOR (COSINE);

Query Plan with Vector Index:

Without Index:
  Scan of 10,000 chunks: 10,000 × distance calculations
  Time: ~1000ms

With Index:
  Hierarchical search tree (HNSW)
  Prune 9,900 non-relevant chunks
  Calculate: ~100 chunks
  Time: ~10ms
  
Performance: 100x faster! ??
```

---

## 5. VECTOR SEARCH QUERY EXAMPLES

### Example 1: Find Similar Chunks

```csharp
// C# using Entity Framework Core with Vector extension

// Search for chunks similar to user query
var queryEmbedding = await embeddingService.GenerateEmbeddingAsync(
    "Tell me about services"
);

var similarChunks = await _context.KnowledgeChunks
    .Where(k => k.DatasetId == datasetId)
    .Where(k => !k.Inactive)
    .Where(k => k.EmbeddingVector != null)
    .AsEnumerable()  // Execute in memory because vectors not yet LINQ-translatable
    .Select(k => new {
        Chunk = k,
        Similarity = CosineSimilarity(queryEmbedding, k.EmbeddingVector)
    })
    .Where(x => x.Similarity >= 0.5)  // Threshold
    .OrderByDescending(x => x.Similarity)
    .Take(5)
    .Select(x => x.Chunk)
    .ToList();

// Result: Top 5 most relevant chunks
```

### Example 2: Batch Finding Similar Chunks

```csharp
// Find all chunks similar to multiple queries

var queries = new[] {
    "Tell me about services",
    "What warranties do you offer?",
    "How much does installation cost?"
};

foreach (var query in queries)
{
    var embedding = await embeddingService.GenerateEmbeddingAsync(query);
    
    var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(
        new FindSimilarChunksInput
        {
            SearchText = query,
            DatasetId = datasetId,
            TopK = 5,
            SimilarityThreshold = 0.5f
        }
    );
    
    Console.WriteLine($"Query: {query}");
    foreach (var chunk in results)
    {
        Console.WriteLine($"  ? {chunk.ChunkText.Substring(0, 50)}...");
    }
}
```

---

## 6. DATA RELATIONSHIPS DIAGRAM (Vertical View)

```
REQUEST FLOW ?

User Input
    ?
    ??? ChatSession created (if new)
    ?   [Stores: DatasetId, UserId, Conversation context]
    ?
    ??? ChatMessage created
    ?   [Stores: UserMessage, SessionId]
    ?
    ??? Query Embedding generated
    ?   [Text ? 1536-dimensional vector]
    ?
    ??? Vector Similarity Search
    ?   ?
    ?   ??? KnowledgeChunk table queried
    ?       WHERE EmbeddingVector COSINE_DISTANCE < threshold
    ?       [Returns: Top 5 relevant chunks]
    ?
    ??? LLM Augmented Prompt Built
    ?   [System Prompt + Retrieved Context + User Query]
    ?
    ??? LLM API Called
    ?   [Claude Haiku responds]
    ?
    ??? ChatMessage Updated
        [Stores: AgentMessage, SourceReferences]
        [SourceReferences JSON includes links to source chunks]

RESPONSE FLOW ?
```

---

## 7. SOURCE REFERENCES DATA STRUCTURE

### SourceReferences JSON in ChatMessage

```json
{
  "SourceReferences": [
    {
      "Source": "https://example.com/services",
      "SourceType": "WebCrawl",
      "SourceTitle": "Services Page",
      "ChunkText": "We offer professional installation services for all window and door products...",
      "SimilarityScore": 0.92  // Optional: relevance score
    },
    {
      "Source": "https://example.com/warranty",
      "SourceType": "WebCrawl",
      "SourceTitle": "Warranty Information",
      "ChunkText": "Service warranty coverage is included with every purchase...",
      "SimilarityScore": 0.89
    },
    {
      "Source": "Manual Entry",
      "SourceType": "Manual",
      "SourceTitle": "Manually Added",
      "ChunkText": "Additional context added by admin...",
      "SimilarityScore": 0.87
    }
  ]
}
```

---

## 8. DATASET CONFIGURATION JSON

```json
{
  "web": {
    "baseUrl": "https://example.com",
    "maxDepth": 3,
    "excludePatterns": ["/admin", "/api"]
  },
  "chunking": {
    "maxChars": 1000,
    "overlapChars": 100,
    "strategy": "sliding_window"
  },
  "retrieval": {
    "topK": 5,
    "similarity_threshold": 0.5,
    "filter_inactive": true
  },
  "systemPrompt": "You are a helpful customer service...",
  "embedding": {
    "provider": "openai",
    "model": "text-embedding-3-small"
  }
}
```

---

## 9. COMPLETE SCHEMA OVERVIEW

```
????????????????????????????????????????????????????????????????
?                  KNOWLEDGE BASE SYSTEM                       ?
????????????????????????????????????????????????????????????????
?                                                              ?
?  CONFIGURATION LAYER:                                        ?
?  ?????????????????????????????????????????????????????????? ?
?  ? Dataset                                                ? ?
?  ?  • Controls agent behavior (SystemPrompt)             ? ?
?  ?  • Links to all KnowledgeChunks                       ? ?
?  ?  • Stores JSON configuration                          ? ?
?  ?????????????????????????????????????????????????????????? ?
?                          ?                                   ?
?                    1 ? Many                                 ?
?                          ?                                   ?
?  CONTENT LAYER:          ?                                   ?
?  ?????????????????????????????????????????????????????????? ?
?  ? KnowledgeChunk ? VECTOR INDEXED                        ? ?
?  ?  • ChunkText: Actual content                           ? ?
?  ?  • EmbeddingVector: 1536-dim vector                    ? ?
?  ?  • SourceType: How it was created                      ? ?
?  ?  • LastIndexedAt: When embedding was computed         ? ?
?  ?  • Search: Cosine similarity on EmbeddingVector       ? ?
?  ?????????????????????????????????????????????????????????? ?
?                          ?                                   ?
?                    Referenced by                             ?
?                          ?                                   ?
?  CONVERSATION LAYER:     ?                                   ?
?  ?????????????????????????????????????????????????????????? ?
?  ? ChatSession                                            ? ?
?  ?  • Maintains conversation context                     ? ?
?  ?  • Links to Dataset                                   ? ?
?  ?  • Contains 1:Many ChatMessages                       ? ?
?  ?????????????????????????????????????????????????????????? ?
?                          ?                                   ?
?                    1 ? Many                                 ?
?                          ?                                   ?
?                          ?                                   ?
?  ?????????????????????????????????????????????????????????? ?
?  ? ChatMessage                                            ? ?
?  ?  • UserMessage: What user asked                       ? ?
?  ?  • AgentMessage: LLM response                         ? ?
?  ?  • SourceReferences: Links to knowledge chunks       ? ?
?  ?    (includes chunk text + source URL)                 ? ?
?  ?????????????????????????????????????????????????????????? ?
?                                                              ?
?  During Response Generation:                                ?
?  1. Query Vector Generated from UserMessage                 ?
?  2. Similarity Search Against KnowledgeChunk.EmbeddingVector?
?  3. Top 5 Chunks Retrieved with SourceReferences           ? ?
?  4. SourceReferences Added to ChatMessage                  ? ?
?                                                              ?
????????????????????????????????????????????????????????????????
```

---

## 10. SQL QUERIES FOR ANALYSIS

### Find Average Chunks Per Dataset

```sql
SELECT 
    d.[Name],
    COUNT(kc.[Id]) AS ChunkCount,
    AVG(CAST(kc.[TokenCount] AS FLOAT)) AS AvgTokens,
    COUNT(CASE WHEN kc.[EmbeddingVector] IS NOT NULL THEN 1 END) 
        AS ChunksWithEmbeddings,
    MAX(kc.[LastIndexedAt]) AS LastIndexed
FROM [dbo].[Dataset] d
LEFT JOIN [dbo].[KnowledgeChunk] kc 
    ON d.[Id] = kc.[DatasetId]
WHERE d.[IsDeleted] = 0
GROUP BY d.[Id], d.[Name]
ORDER BY ChunkCount DESC;
```

### Find Chunks Missing Embeddings

```sql
SELECT 
    [Id],
    [DatasetId],
    [ChunkText],
    [CreationTime],
    CASE WHEN [EmbeddingVector] IS NULL 
        THEN 'MISSING' 
        ELSE 'OK' 
    END AS EmbeddingStatus
FROM [dbo].[KnowledgeChunk]
WHERE [DatasetId] = @DatasetId
  AND [EmbeddingVector] IS NULL
  AND [IsDeleted] = 0
ORDER BY [CreationTime] DESC;
```

### Find Most Referenced Chunks in Conversations

```sql
SELECT TOP 10
    kc.[Id],
    kc.[ChunkText],
    COUNT(DISTINCT cm.[SessionId]) AS SessionsReferenced,
    COUNT(DISTINCT cm.[Id]) AS TimesReferenced
FROM [dbo].[KnowledgeChunk] kc
CROSS APPLY STRING_SPLIT(cm.[SourceReferences], '"chunkText"')
JOIN [dbo].[ChatMessage] cm 
    ON cm.[SourceReferences] LIKE '%' + 
       REPLACE(kc.[ChunkText], '"', '\"') + '%'
WHERE kc.[IsDeleted] = 0
GROUP BY kc.[Id], kc.[ChunkText]
ORDER BY TimesReferenced DESC;
```

---

## Summary

**Key Insights:**

1. **Dataset**: Configuration & control center
2. **KnowledgeChunk**: The actual knowledge (with embeddings)
3. **ChatSession**: Conversation container
4. **ChatMessage**: Individual messages with references
5. **EmbeddingVector**: The secret sauce (1536-dim similarity search)
6. **SourceReferences**: Transparency & citation support

**Critical Flow:**
```
User Query
  ? Embedding Generated
  ? Vector Search on KnowledgeChunk.EmbeddingVector
  ? Top 5 Chunks Retrieved
  ? Context Built
  ? LLM Called
  ? Response + SourceReferences Stored in ChatMessage
  ? User Sees Response + Links
```

