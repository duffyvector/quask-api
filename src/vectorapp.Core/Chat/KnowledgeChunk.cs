using vectorapp.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using vectorapp.Configuration;

namespace vectorapp.Chat;

[Table("KnowledgeChunks")]
public class KnowledgeChunk : Entity, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public virtual KnowledgeSourceType SourceType { get; set; }

    /// <summary>
    /// The source/origin of this chunk:
    /// - For WebCrawl: the URL (e.g., https://example.com/products)
    /// - For FAQ: the document name or section title
    /// - For Manual: "Manual Entry" or the document path
    /// - Can be null for backward compatibility
    /// </summary>
    [StringLength(2000)]
    public virtual string Source { get; set; }

    [Required]
    public virtual string ChunkText { get; set; }

    public virtual int ChunkIndex { get; set; }

    public virtual int TokenCount { get; set; }

    [Column(TypeName = "VECTOR(1536)")]
    public virtual float[]? EmbeddingVector { get; set; }

    public virtual bool Inactive { get; set; }

    public virtual DateTime LastIndexedAt { get; set; }

    public virtual Guid? DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Dataset DatasetFk { get; set; }

    /// <summary>
    /// External unique key for identifying chunks from API calls or web crawls.
    /// This field should be populated by external sources and is used for deduplication and clearing.
    /// Example: For API sources, this could be a document ID or URL identifier.
    /// For web crawls, this could be a normalized URL.
    /// The Source field can contain the actual URL/location while ExternalKey holds the unique identifier.
    /// </summary>
    [StringLength(200)]
    public virtual string ExternalKey { get; set; }

    /// <summary>
    /// Hash of the chunk text used to detect when content has changed.
    /// Computed using .NET's HashCode.GetHashCode() on the ChunkText.
    /// If the text is modified, this hash will differ from the current text hash,
    /// indicating that the embedding needs recalculation.
    /// </summary>
    public virtual int TextContentHash { get; set; }

    /// <summary>
    /// Indicates whether the embedding vector is stale (out of sync with current text).
    /// Set to true when ChunkText is modified, indicating the embedding needs recalculation.
    /// Automatically calculated based on TextContentHash vs current text hash.
    /// </summary>
    [NotMapped]
    public virtual bool IsEmbeddingStale
    {
        get
        {
            if (EmbeddingVector == null || EmbeddingVector.Length == 0)
                return true; // No embedding yet

            return TextContentHash != GetTextHash(ChunkText);
        }
    }

    /// <summary>
    /// Calculates the hash of the given text.
    /// Uses .NET's HashCode.GetHashCode() for consistent hashing.
    /// </summary>
    public static int GetTextHash(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        return text.GetHashCode();
    }

    /// <summary>
    /// Updates the TextContentHash based on the current ChunkText.
    /// Call this method after modifying ChunkText to track the change.
    /// </summary>
    public virtual void UpdateTextHash()
    {
        TextContentHash = GetTextHash(ChunkText);
    }

}