using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Chat.Dtos;

/// <summary>
/// Request DTO for adding text content as knowledge chunks via API.
/// The text will be automatically chunked based on the dataset's configuration.
/// </summary>
public class AddTextAsKnowledgeChunksRequest
{
    /// <summary>
    /// The dataset ID where chunks will be created
    /// </summary>
    [Required]
    public Guid DatasetId { get; set; }

    /// <summary>
    /// The raw text content to be chunked and added as knowledge chunks
    /// </summary>
    [Required]
    [StringLength(int.MaxValue, MinimumLength = 1)]
    public string TextContent { get; set; }

    /// <summary>
    /// Source identifier for the content (e.g., document name, URL, or "Manual Entry")
    /// </summary>
    [StringLength(2000)]
    public string Source { get; set; } = "Manual Entry";

    /// <summary>
    /// External unique key for identifying chunks from this source.
    /// This field is used to:
    /// 1. Group related chunks (e.g., all chunks from a specific URL or API request)
    /// 2. Identify existing chunks for clearing/replacing
    /// 3. Track the origin of chunks for deduplication
    /// </summary>
    [StringLength(200)]
    public string ExternalKey { get; set; }

    /// <summary>
    /// If true, clears all existing chunks with the same ExternalKey before adding new ones.
    /// Useful for updating/replacing chunks from a specific source.
    /// Default: false
    /// </summary>
    public bool ClearExistingChunks { get; set; } = false;

    /// <summary>
    /// Whether to calculate embeddings for the created chunks immediately
    /// </summary>
    public bool CalculateEmbeddingsAfter { get; set; } = true;

    /// <summary>
    /// Custom chunking parameters (optional). If not provided, uses dataset defaults.
    /// </summary>
    public CustomChunkingConfig CustomChunking { get; set; }
}

/// <summary>
/// Custom chunking configuration for per-request override
/// </summary>
public class CustomChunkingConfig
{
    /// <summary>
    /// Maximum characters per chunk
    /// </summary>
    public int? MaxChars { get; set; }

    /// <summary>
    /// Overlap characters between chunks for context preservation
    /// </summary>
    public int? OverlapChars { get; set; }
}

/// <summary>
/// Response DTO for the AddTextAsKnowledgeChunks operation
/// </summary>
public class AddTextAsKnowledgeChunksResponse
{
    /// <summary>
    /// Whether the operation completed successfully
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Total number of chunks created from the text
    /// </summary>
    public int ChunksCreated { get; set; }

    /// <summary>
    /// Summary message about the operation
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// List of any errors that occurred during processing
    /// </summary>
    public List<string> Errors { get; set; } = new List<string>();

    /// <summary>
    /// Result of embedding calculation if requested
    /// </summary>
    public CalculateEmbeddingsResponse EmbeddingResult { get; set; }

    /// <summary>
    /// How long the operation took
    /// </summary>
    public TimeSpan Duration { get; set; }
}
