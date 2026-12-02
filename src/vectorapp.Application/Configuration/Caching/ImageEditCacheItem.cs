using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Caching;

/// <summary>
/// Cache item for storing image edit requests and results
/// Used for quick lookups during testing and repeated operations
/// </summary>
[Serializable]
public class ImageEditCacheItem
{
    /// <summary>
    /// Unique identifier for this cache entry
    /// </summary>
    public string CacheKey { get; set; }

    /// <summary>
    /// Original image URL (or base64 hash for identification)
    /// </summary>
    public string OriginalImageHash { get; set; }

    /// <summary>
    /// The editing prompt/instructions
    /// </summary>
    public string EditingPrompt { get; set; }

    /// <summary>
    /// Edited image base64 data
    /// </summary>
    public string EditedImageBase64 { get; set; }

    /// <summary>
    /// Edited image URL in blob storage
    /// </summary>
    public string EditedImageUrl { get; set; }

    /// <summary>
    /// Quality score from the edit operation
    /// </summary>
    public float QualityScore { get; set; }

    /// <summary>
    /// Confidence score from the API
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Description of the edit that was performed
    /// </summary>
    public string EditDescription { get; set; }

    /// <summary>
    /// Additional metadata about the edit
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; }

    /// <summary>
    /// Raw API response for debugging
    /// </summary>
    public string RawApiResponse { get; set; }

    /// <summary>
    /// Timestamp when the cache entry was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingTimeMs { get; set; }

    /// <summary>
    /// Whether this was a two-reference edit
    /// </summary>
    public bool IsTwoReferenceEdit { get; set; }

    /// <summary>
    /// Hash of reference image if two-reference edit
    /// </summary>
    public string ReferenceImageHash { get; set; }

    public ImageEditCacheItem()
    {
        CreatedAt = DateTime.UtcNow;
        Metadata = new Dictionary<string, object>();
    }
}
