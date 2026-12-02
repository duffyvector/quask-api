-- ============================================================
-- DIAGNOSTIC QUERY: Check Warranty Content in Knowledge Base
-- ============================================================
-- Connection: localgeotours database on quask
-- Purpose: Find warranty-related chunks and check if they have embeddings

-- Step 1: Check if warranty chunks exist (VERIFIED: 121 chunks found, 118 with embeddings)
SELECT 
    COUNT(*) as WarrantyChunkCount,
    COUNT(CASE WHEN EmbeddingVector IS NOT NULL THEN 1 END) as WithEmbeddings,
    COUNT(CASE WHEN EmbeddingVector IS NULL THEN 1 END) as MissingEmbeddings,
    COUNT(CASE WHEN Inactive = 0 THEN 1 END) as ActiveChunks
FROM KnowledgeChunks 
WHERE ChunkText LIKE '%warranty%' 
   OR ChunkText LIKE '%guarantee%'
   OR ChunkText LIKE '%coverage%';

-- FIND THE DATASET WITH WARRANTY CHUNKS
SELECT TOP 5
    d.Id,
    d.Name,
    COUNT(kc.Id) as WarrantyChunks,
    STRING_AGG(CAST(kc.DatasetId AS VARCHAR(MAX)), ',') as DatasetIds
FROM KnowledgeChunks kc
JOIN Datasets d ON kc.DatasetId = d.Id
WHERE kc.ChunkText LIKE '%warranty%' 
   OR kc.ChunkText LIKE '%guarantee%'
   OR kc.ChunkText LIKE '%coverage%'
GROUP BY d.Id, d.Name
ORDER BY COUNT(kc.Id) DESC;

-- Step 2: Get all warranty-related chunks with details
SELECT 
    Id,
    ChunkIndex,
    Source,
    SourceType,
    LEFT(ChunkText, 150) as ChunkPreview,
    Inactive,
    CASE 
        WHEN EmbeddingVector IS NULL THEN 'NO EMBEDDING'
        WHEN DATALENGTH(EmbeddingVector) = 0 THEN 'EMPTY VECTOR'
        ELSE 'HAS EMBEDDING'
    END as EmbeddingStatus,
    DATALENGTH(EmbeddingVector) as VectorSizeBytes,
    LastIndexedAt,
    DatasetId
FROM KnowledgeChunks 
WHERE ChunkText LIKE '%warranty%' 
   OR ChunkText LIKE '%guarantee%'
   OR ChunkText LIKE '%coverage%'
ORDER BY DatasetId, Source, ChunkIndex;

-- Step 3: Count chunks by dataset
SELECT 
    d.Name as DatasetName,
    d.Id as DatasetId,
    COUNT(kc.Id) as TotalChunks,
    COUNT(CASE WHEN kc.ChunkText LIKE '%warranty%' OR kc.ChunkText LIKE '%guarantee%' THEN 1 END) as WarrantyChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL THEN 1 END) as ChunksWithEmbeddings,
    COUNT(CASE WHEN kc.Inactive = 0 THEN 1 END) as ActiveChunks
FROM Datasets d
LEFT JOIN KnowledgeChunks kc ON d.Id = kc.DatasetId
GROUP BY d.Name, d.Id
ORDER BY d.Name;

-- Step 4: Check specific dataset's statistics
-- Replace with your actual dataset ID if you know it
SELECT TOP 1
    d.Id,
    d.Name,
    COUNT(kc.Id) as TotalChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL THEN 1 END) as ChunksWithEmbeddings,
    COUNT(CASE WHEN kc.Inactive = 0 THEN 1 END) as ActiveChunks,
    COUNT(CASE WHEN kc.EmbeddingVector IS NOT NULL AND kc.Inactive = 0 THEN 1 END) as SearchableChunks
FROM Datasets d
LEFT JOIN KnowledgeChunks kc ON d.Id = kc.DatasetId
GROUP BY d.Id, d.Name
ORDER BY COUNT(kc.Id) DESC;

-- Step 5: Get all datasets to find the right one
SELECT 
    Id,
    Name,
    CreationTime,
    TenantId
FROM Datasets
ORDER BY CreationTime DESC;

-- CRITICAL: Check if your dataset has StringReplacements configured
SELECT 
    d.Id,
    d.Name,
    d.StringReplacements,
    d.AgentLogic,
    CASE WHEN d.StringReplacements IS NULL OR d.StringReplacements = '' THEN 'NO CONFIG' ELSE 'HAS CONFIG' END as ReplacementStatus
FROM Datasets d
ORDER BY d.CreationTime DESC;
