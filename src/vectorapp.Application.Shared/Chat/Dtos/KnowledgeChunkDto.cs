using vectorapp.Enums;

using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Chat.Dtos;

public class KnowledgeChunkDto : EntityDto
{
    public KnowledgeSourceType SourceType { get; set; }

    /// <summary>
    /// The source/origin of this chunk (URL, document path, or "Manual Entry")
    /// </summary>
    public string Source { get; set; }

    public string ChunkText { get; set; }

    public int ChunkIndex { get; set; }

    public int TokenCount { get; set; }

    public bool Inactive { get; set; }

    public DateTime LastIndexedAt { get; set; }

    public Guid? DatasetId { get; set; }

    /// <summary>
    /// External unique key for identifying chunks from API calls or web crawls.
    /// </summary>
    public string ExternalKey { get; set; }
}