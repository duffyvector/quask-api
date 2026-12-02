using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using Castle.Core.Logging;
using Microsoft.EntityFrameworkCore;
using vectorapp.Chat;

namespace vectorapp.Application.Chat;

/// <summary>
/// Service for managing knowledge chunk embeddings and detecting when they need recalculation.
/// </summary>
public interface IEmbeddingValidationService : ITransientDependency
{
    /// <summary>
    /// Checks if a knowledge chunk's embedding is stale (out of sync with current text).
    /// </summary>
    bool IsEmbeddingStale(KnowledgeChunk chunk);

    /// <summary>
    /// Gets all chunks in a dataset with stale embeddings.
    /// </summary>
    Task<List<KnowledgeChunk>> GetChunksWithStaleEmbeddingsAsync(Guid datasetId);

    /// <summary>
    /// Gets all chunks in a dataset that are missing embeddings.
    /// </summary>
    Task<List<KnowledgeChunk>> GetChunksWithMissingEmbeddingsAsync(Guid datasetId);

    /// <summary>
    /// Gets chunks that need embedding recalculation (either stale or missing).
    /// </summary>
    Task<List<KnowledgeChunk>> GetChunksThatNeedEmbeddingsAsync(Guid datasetId);

    /// <summary>
    /// Marks a chunk's embedding as needing recalculation by detecting text change.
    /// </summary>
    void MarkEmbeddingAsStale(KnowledgeChunk chunk);

    /// <summary>
    /// Marks a chunk's embedding as current by updating its text hash.
    /// Call this after successfully calculating an embedding.
    /// </summary>
    void MarkEmbeddingAsCurrent(KnowledgeChunk chunk);

    /// <summary>
    /// Gets statistics about embeddings in a dataset.
    /// </summary>
    Task<EmbeddingStatisticsDto> GetEmbeddingStatisticsAsync(Guid datasetId);
}

/// <summary>
/// DTO for embedding statistics
/// </summary>
public class EmbeddingStatisticsDto
{
    public Guid DatasetId { get; set; }
    public int TotalChunks { get; set; }
    public int ChunksWithEmbeddings { get; set; }
    public int ChunksWithStaleEmbeddings { get; set; }
    public int ChunksWithoutEmbeddings { get; set; }
    public int ChunksThatNeedRecalculation { get; set; }
    public double EmbeddingCompletionPercentage { get; set; }
}

public class EmbeddingValidationService : IEmbeddingValidationService
{
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public EmbeddingValidationService(
        IRepository<KnowledgeChunk> knowledgeChunkRepository)
    {
        _knowledgeChunkRepository = knowledgeChunkRepository;
    }

    /// <summary>
    /// Checks if a knowledge chunk's embedding is stale.
    /// Embedding is stale if:
    /// 1. No embedding vector exists, OR
    /// 2. The TextContentHash doesn't match the current text hash
    /// </summary>
    public bool IsEmbeddingStale(KnowledgeChunk chunk)
    {
        if (chunk == null)
            return true;

        // No embedding exists
        if (chunk.EmbeddingVector == null || chunk.EmbeddingVector.Length == 0)
            return true;

        // Text has changed since embedding was calculated
        var currentTextHash = KnowledgeChunk.GetTextHash(chunk.ChunkText);
        return chunk.TextContentHash != currentTextHash;
    }

    /// <summary>
    /// Gets all chunks with embeddings that are stale (text changed since embedding was calculated).
    /// </summary>
    public async Task<List<KnowledgeChunk>> GetChunksWithStaleEmbeddingsAsync(Guid datasetId)
    {
        var chunks = await _knowledgeChunkRepository.GetAll()
            .Where(k => k.DatasetId == datasetId &&
                       k.EmbeddingVector != null &&
                       k.EmbeddingVector.Length > 0)
            .ToListAsync();

        // Filter for stale embeddings (in-memory comparison of hashes)
        var staleChunks = chunks
            .Where(k => KnowledgeChunk.GetTextHash(k.ChunkText) != k.TextContentHash)
            .ToList();

        return staleChunks;
    }

    /// <summary>
    /// Gets all chunks in a dataset that don't have embeddings yet.
    /// </summary>
    public async Task<List<KnowledgeChunk>> GetChunksWithMissingEmbeddingsAsync(Guid datasetId)
    {
        var chunks = await _knowledgeChunkRepository.GetAll()
            .Where(k => k.DatasetId == datasetId &&
                       (k.EmbeddingVector == null || k.EmbeddingVector.Length == 0))
            .ToListAsync();

        return chunks;
    }

    /// <summary>
    /// Gets all chunks that need embedding recalculation (stale or missing).
    /// </summary>
    public async Task<List<KnowledgeChunk>> GetChunksThatNeedEmbeddingsAsync(Guid datasetId)
    {
        var staleChunks = await GetChunksWithStaleEmbeddingsAsync(datasetId);
        var missingChunks = await GetChunksWithMissingEmbeddingsAsync(datasetId);

        // Combine and deduplicate
        var allChunks = staleChunks.Concat(missingChunks)
            .GroupBy(k => k.Id)
            .Select(g => g.First())
            .ToList();

        return allChunks;
    }

    /// <summary>
    /// Detects if chunk text has changed and marks embedding as stale.
    /// </summary>
    public void MarkEmbeddingAsStale(KnowledgeChunk chunk)
    {
        if (chunk == null)
            return;

        // Don't update the hash - that's the whole point of marking it as stale
        // The embedding is now out of sync with the current text
        Logger.Debug($"Marked embedding as stale for chunk {chunk.Id}. Text changed.");
    }

    /// <summary>
    /// Updates the text hash to match current text, marking embedding as current.
    /// Call this after successfully calculating an embedding.
    /// </summary>
    public void MarkEmbeddingAsCurrent(KnowledgeChunk chunk)
    {
        if (chunk == null)
            return;

        chunk.UpdateTextHash();
        Logger.Debug($"Marked embedding as current for chunk {chunk.Id}. TextContentHash updated to {chunk.TextContentHash}");
    }

    /// <summary>
    /// Gets embedding statistics for a dataset.
    /// </summary>
    public async Task<EmbeddingStatisticsDto> GetEmbeddingStatisticsAsync(Guid datasetId)
    {
        var allChunks = await _knowledgeChunkRepository.GetAll()
            .Where(k => k.DatasetId == datasetId)
            .ToListAsync();

        var chunksWithEmbeddings = allChunks
            .Where(k => k.EmbeddingVector != null && k.EmbeddingVector.Length > 0)
            .ToList();

        var chunksWithStaleEmbeddings = chunksWithEmbeddings
            .Where(k => KnowledgeChunk.GetTextHash(k.ChunkText) != k.TextContentHash)
            .ToList();

        var chunksWithoutEmbeddings = allChunks
            .Where(k => k.EmbeddingVector == null || k.EmbeddingVector.Length == 0)
            .ToList();

        var chunksThatNeedRecalculation = chunksWithStaleEmbeddings.Count + chunksWithoutEmbeddings.Count;

        return new EmbeddingStatisticsDto
        {
            DatasetId = datasetId,
            TotalChunks = allChunks.Count,
            ChunksWithEmbeddings = chunksWithEmbeddings.Count,
            ChunksWithStaleEmbeddings = chunksWithStaleEmbeddings.Count,
            ChunksWithoutEmbeddings = chunksWithoutEmbeddings.Count,
            ChunksThatNeedRecalculation = chunksThatNeedRecalculation,
            EmbeddingCompletionPercentage = allChunks.Count == 0 ? 0 : (chunksWithEmbeddings.Count * 100.0 / allChunks.Count)
        };
    }
}
