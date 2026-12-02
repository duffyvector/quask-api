# Knowledge Chunks Documentation Index

## ?? Complete Visual Documentation Suite

This documentation suite provides comprehensive visual guidance for developers on how knowledge chunks are submitted, processed, and managed in the vectorapp system.

---

## ?? Documentation Files

### 1. **KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md** 
   *The Main Reference Document*

   **Purpose**: Complete data flow from submission through retrieval
   
   **Contents**:
   - ? Overview of the system
   - ? Submission Methods & Flow (all 4 methods: API, WebCrawl, CSV, Manual)
   - ? Detailed Processing Pipeline (7-step text chunking process)
   - ? Entity Relationship Diagram (Database schema)
   - ? Data Flow by Source Type (with database state examples)
   - ? Querying & Retrieval (RAG search flow)
   - ? Key Relationships & Constraints
   - ? Configuration Reference

   **Best For**: 
   - Understanding the big picture
   - New developer onboarding
   - Design review meetings
   - API integration planning

   **Highlights**:
   - Visual representation of all submission methods
   - Step-by-step chunking pipeline with examples
   - Clear ER diagram with all relationships
   - Source type tracking examples

---

### 2. **KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md**
   *The Quick Lookup Guide*

   **Purpose**: Fast reference for developers working with the API
   
   **Contents**:
   - ? Submission Methods Comparison Table (which method to use?)
   - ? Chunk Properties Explained (detailed property descriptions)
   - ? API Response Examples (success and error responses)
   - ? Common Operations (step-by-step walkthroughs)
   - ? Filtering & Searching (query parameters and examples)
   - ? Error Handling (common errors and solutions)

   **Best For**:
   - Daily development work
   - API integration
   - Debugging
   - Quick lookups

   **Highlights**:
   - Clear property descriptions with ranges and constraints
   - Real API request/response examples
   - Common operations with timeline breakdowns
   - Error scenarios with solutions

---

### 3. **KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md**
   *The Technical Deep Dive*

   **Purpose**: System architecture, request processing, and database details
   
   **Contents**:
   - ? System Architecture Overview (complete layered architecture)
   - ? Request Processing Pipeline (8-stage detailed flow)
   - ? Vector Similarity Search Pipeline (5-step similarity search)
   - ? Database Relationship Diagram (schema with indexes)

   **Best For**:
   - System design discussions
   - Performance optimization
   - Database administration
   - Backend architecture review

   **Highlights**:
   - Complete layered architecture diagram
   - Detailed 8-stage request processing with exact database operations
   - Vector search math explanation
   - Index and query optimization details

---

## ?? Use Case Guide: Which Document to Read?

```
???????????????????????????????????????????????????????????????????
? I WANT TO... ? BEST DOCUMENT                                    ?
???????????????????????????????????????????????????????????????????
?                                                                  ?
? Understand the overall architecture                             ?
? ? KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md             ?
?                                                                  ?
? Build an API client to submit chunks                            ?
? ? KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md                   ?
?   (See "API Response Examples" section)                         ?
?                                                                  ?
? Debug why my chunks aren't being found                          ?
? ? KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md                   ?
?   (See "Error Handling" section)                                ?
?                                                                  ?
? Understand the chunking algorithm                               ?
? ? KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md                ?
?   (See "Detailed Processing Pipeline" section)                  ?
?                                                                  ?
? Design a new feature for knowledge management                   ?
? ? KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md                ?
?   (See "Entity Relationship Diagram" section)                   ?
?                                                                  ?
? Optimize vector search performance                              ?
? ? KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md             ?
?   (See "Database Relationship Diagram" section)                 ?
?                                                                  ?
? Onboard a new developer quickly                                 ?
? ? KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md                ?
?   (Read from top to bottom)                                     ?
?                                                                  ?
? Compare submission methods to choose one                        ?
? ? KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md                   ?
?   (See "Submission Methods At A Glance" section)                ?
?                                                                  ?
? Understand chunk properties for my data model                   ?
? ? KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md                   ?
?   (See "Chunk Properties Explained" section)                    ?
?                                                                  ?
? Trace the request from API to database                          ?
? ? KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md             ?
?   (See "Request Processing Pipeline" section)                   ?
?                                                                  ?
? Understand how RAG search works                                 ?
? ? KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md                ?
?   (See "Querying & Retrieval" section)                          ?
?                                                                  ?
???????????????????????????????????????????????????????????????????
```

---

## ?? Related Documentation

### Existing Reference Documents
- `API_USAGE_EXAMPLES.md` - Practical code examples
- `API_KNOWLEDGE_CHUNKS_QUICK_REFERENCE.md` - API endpoints
- `API_BULK_KNOWLEDGE_CHUNKS_IMPLEMENTATION.md` - Implementation details
- `VECTOR_SEARCH_USAGE_EXAMPLES.md` - Vector search examples
- `CHAT_API_QUICK_REFERENCE.md` - Chat integration

### Source Code Files
- `src/vectorapp.Application/Chat/KnowledgeChunksAppService.cs` - Main service
- `src/vectorapp.Core/Chat/KnowledgeChunk.cs` - Entity definition
- `src/vectorapp.Core/Config/Dataset.cs` - Dataset entity
- `src/vectorapp.Application/Configuration/TextChunkingService.cs` - Chunking logic
- `src/vectorapp.Application/Chat/EmbeddingService.cs` - Embedding generation

---

## ?? Key Statistics & Specifications

```
VECTOR EMBEDDING SPECIFICATIONS:
?? Dimensions: 1536 (OpenAI standard)
?? Type: float[] (PostgreSQL vector type)
?? Similarity Metric: Cosine Distance (cosine_similarity)
?? Range: 0.0 to 1.0 (0=different, 1=identical)
?? Default Threshold: 0.6
?? Default TopK: 5
?? Indexed: Yes (ivfflat)

TEXT CHUNKING DEFAULTS:
?? Max Chars: 1000
?? Overlap Chars: 100
?? Split Strategy: Paragraph ? Sentence ? Fixed Size
?? Metadata Format: "chunk_X|source:Y|position:Z"

DATABASE:
?? Primary Key: KnowledgeChunks.Id (int auto-increment)
?? Foreign Key: KnowledgeChunks.DatasetId ? Datasets.Id (GUID)
?? Typical Size: ~1KB per chunk (text + metadata)
?? Vector Storage: ~6KB per embedding (1536 floats × 4 bytes)
?? Multi-tenant: Yes (TenantId column)
?? Soft Delete: Yes (IsDeleted flag)
?? Audit Trail: Yes (CreationTime, LastModificationTime, etc.)

PERFORMANCE:
?? Chunk Generation: ~50-100ms per 1000 chars
?? Embedding Generation: ~2 seconds per chunk
?? Similarity Search: <100ms for 100 chunks
?? Average Batch Size: 10-50 chunks
?? Typical API Response: 2-30 seconds (depending on embeddings)

API THROUGHPUT:
?? Chunks per Batch: 10-1000
?? Bytes per Request: 100KB-10MB typical
?? Rate Limit: Per embedding service (OpenAI: 3500 RPM)
?? Concurrent Requests: As per app configuration
```

---

## ?? Typical Workflows

### Workflow 1: Upload Product Documentation
```
1. Extract text from PDF/DOCX file
2. POST /api/knowledgeChunks/AddTextAsKnowledgeChunks
   • TextContent: [extracted text]
   • Source: "Product Guide Q1"
   • CalculateEmbeddingsAfter: true
3. Monitor response
   • ChunksCreated: 45
   • EmbeddingResult: Success
4. Chunks ready for RAG search
```

### Workflow 2: Crawl Website for Knowledge
```
1. GET existing chunks (optional check)
2. POST /api/webCrawl/CrawlWebsite
   • BaseUrlOverride: "https://help.example.com"
   • ClearExistingChunks: false
   • CalculateEmbeddingsAfter: true
3. Monitor crawling progress
   • PagesCrawled: 15
   • ChunksCreated: 156
4. Chunks indexed with URLs
```

### Workflow 3: Search for Similar Content
```
1. User Query: "How do I reset my password?"
2. POST /api/knowledgeChunks/FindSimilarChunks
   • SearchText: "How do I reset my password?"
   • DatasetId: [selected dataset]
   • TopK: 5
3. Receive top 5 matching chunks
   • Sorted by similarity (highest first)
   • Each with source attribution
4. Use in chat response
```

---

## ?? Quick Start Paths

### Path A: Understand the System (30 minutes)
1. Read: **KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md** (Overview section)
2. Skim: **KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md** (Architecture section)
3. Reference: **KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md** (Keep handy)

### Path B: Implement an API Client (1 hour)
1. Reference: **KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md** (API Response Examples)
2. Study: `API_USAGE_EXAMPLES.md`
3. Code: Build client using examples
4. Test: Use response examples for validation

### Path C: Debug Knowledge Chunk Issues (15 minutes)
1. Check: **KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md** (Error Handling)
2. Verify: **KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md** (Request Pipeline)
3. Review: Database state using queries from ER diagram

### Path D: Optimize Performance (1-2 hours)
1. Study: **KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md** (Full document)
2. Analyze: Database indexes and query plans
3. Review: Configuration in code
4. Implement: Performance improvements

---

## ?? Document Organization

### By Audience

**Frontend Developers**:
- Start with: KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md (API section)
- Then read: API_USAGE_EXAMPLES.md

**Backend Developers**:
- Start with: KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md
- Deep dive: KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md

**DevOps / Database Admins**:
- Focus on: KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md (Database section)
- Reference: Configuration details in code

**Product Managers / Tech Leads**:
- Read: KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md (Overview section)
- Reference: Key Statistics in this index

### By Section Depth

**Shallow Dive** (5-10 min):
- Submission Methods comparison
- Response examples
- Error handling

**Medium Dive** (30-45 min):
- Complete data flow
- Chunking algorithm
- API integration

**Deep Dive** (60+ min):
- Architecture diagrams
- Request processing pipeline
- Database design
- Performance optimization

---

## ? Validation Checklist

Use this checklist to validate your understanding:

- [ ] I understand all 4 submission methods (API, WebCrawl, CSV, Manual)
- [ ] I can explain the text chunking algorithm
- [ ] I know what properties are on KnowledgeChunk entity
- [ ] I understand the Database relationship (Dataset ? KnowledgeChunks)
- [ ] I can trace a request from API to database
- [ ] I know how vector embeddings enable similarity search
- [ ] I understand the chunk indexing strategy per source
- [ ] I can build a client that submits chunks correctly
- [ ] I know where to find chunks without embeddings
- [ ] I understand cosine similarity and the 0-1 score range
- [ ] I can explain multi-tenant data isolation
- [ ] I know the default chunk configuration (MaxChars, Overlap)

---

## ?? Common Tasks Reference

### Task: Upload Large Document
- File: KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md
- Section: "OPERATION: Upload 10MB Product Documentation"

### Task: Crawl Website
- File: KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md
- Section: "OPERATION: Crawl Website (10 Pages)"

### Task: Fix Chunks Without Embeddings
- File: KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md
- Section: "OPERATION: Calculate Embeddings for Chunks Without Vectors"

### Task: Debug Search Issues
- File: KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md
- Section: "OPERATION: Find Similar Chunks for a Query"

### Task: Optimize Database Queries
- File: KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md
- Section: "Database Relationship Diagram - COMMON QUERIES"

---

## ?? Support & Questions

### If you're stuck on...

**"How do I...?"** ? KNOWLEDGE_CHUNKS_VISUAL_QUICK_REFERENCE.md
- Fast answers with examples
- Common operations section
- Error handling section

**"Why is...?"** ? KNOWLEDGE_CHUNKS_SYSTEM_ARCHITECTURE_DIAGRAMS.md
- Detailed request pipeline
- Database schema details
- Performance considerations

**"What happens when...?"** ? KNOWLEDGE_CHUNKS_DATA_FLOW_AND_ER_DIAGRAM.md
- Complete flow documentation
- Stage-by-stage processing
- Source type tracking

---

## ?? Document Maintenance

**Last Updated**: 2024-01-15  
**Version**: 1.0  
**Status**: Complete & Ready for Production

**Covers**:
- ? KnowledgeChunksAppService.cs (all public methods)
- ? TextChunkingService.cs (chunking logic)
- ? EmbeddingService.cs (vector generation)
- ? WebCrawlAppService.cs (website crawling)
- ? Database schema (KnowledgeChunks, Datasets)
- ? API endpoints (all controllers)
- ? Multi-tenant support
- ? Vector similarity search

**Related Updates**:
- When TextChunkingService changes ? Update "Detailed Processing Pipeline"
- When EmbeddingService changes ? Update "Vector Similarity Search Pipeline"
- When database schema changes ? Update "ER Diagram"
- When new source types added ? Update "Data Flow by Source Type"

---

**Created**: January 2024  
**Purpose**: Developer onboarding and reference  
**Audience**: Backend, Frontend, DevOps, Tech Leads  
**Format**: Visual ASCII diagrams + Markdown documentation
