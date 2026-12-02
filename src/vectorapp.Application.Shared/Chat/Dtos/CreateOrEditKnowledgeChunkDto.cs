using vectorapp.Enums;

using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Chat.Dtos;

public class CreateOrEditKnowledgeChunkDto : EntityDto<int?>
{

    public KnowledgeSourceType SourceType { get; set; }

    /// <summary>
    /// The source/origin of this chunk (URL, document path, or "Manual Entry")
    /// </summary>
    [StringLength(2000)]
    public string Source { get; set; }

    [Required]
    public string ChunkText { get; set; }

    public int ChunkIndex { get; set; }

    public int TokenCount { get; set; }

    public bool Inactive { get; set; }

    public DateTime LastIndexedAt { get; set; }

    public Guid? DatasetId { get; set; }

}