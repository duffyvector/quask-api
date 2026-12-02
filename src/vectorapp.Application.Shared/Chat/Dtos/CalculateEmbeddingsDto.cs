using System;
using System.Collections.Generic;

namespace vectorapp.Chat.Dtos;

/// <summary>
/// Request to calculate embeddings for knowledge chunks in a dataset.
/// </summary>
public class CalculateEmbeddingsRequest
{
    /// <summary>
    /// The dataset ID for which to calculate embeddings.
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// If true, only process chunks created after this date.
    /// </summary>
    public DateTime? CreatedAfter { get; set; }

    /// <summary>
    /// If true, skip chunks that already have embeddings calculated.
    /// </summary>
    public bool SkipExisting { get; set; } = true;
}

/// <summary>
/// Response from embedding calculation operation.
/// </summary>
public class CalculateEmbeddingsResponse
{
    /// <summary>
    /// Overall success status of the operation.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Total number of chunks processed.
    /// </summary>
    public int TotalProcessed { get; set; }

    /// <summary>
    /// Number of chunks where embedding was successfully calculated.
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// Number of chunks where embedding calculation failed.
    /// </summary>
    public int FailureCount { get; set; }

    /// <summary>
    /// Descriptive message about the operation result.
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// List of error messages (up to 5 most recent errors).
    /// </summary>
    public List<string> Errors { get; set; }
}
