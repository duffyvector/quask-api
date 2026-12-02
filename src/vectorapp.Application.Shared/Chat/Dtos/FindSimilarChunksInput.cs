using System;

namespace vectorapp.Chat.Dtos;

/// <summary>
/// Input parameters for finding similar knowledge chunks using vector search.
/// </summary>
public class FindSimilarChunksInput
{
    /// <summary>
    /// The search text to find similar chunks for.
    /// </summary>
    public string SearchText { get; set; }

    /// <summary>
    /// The dataset ID to search within.
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// Maximum number of results to return (default: 5).
    /// </summary>
    public int TopK { get; set; } = 5;

    /// <summary>
    /// Minimum similarity score (0-1) required to include a chunk in results (default: 0.6).
    /// Higher values = stricter matching, lower values = more lenient matching.
    /// </summary>
    public float SimilarityThreshold { get; set; } = 0.6f;
}
