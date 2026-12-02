using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Chat.Dtos;

public class GetAllKnowledgeChunksInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public int? SourceTypeFilter { get; set; }

    public string ChunkTextFilter { get; set; }

    public int? MaxChunkIndexFilter { get; set; }
    public int? MinChunkIndexFilter { get; set; }
    public int? MaxTokenCountFilter { get; set; }
    public int? MinTokenCountFilter { get; set; }
    public int? InactiveFilter { get; set; }

    public DateTime? MaxLastIndexedAtFilter { get; set; }
    public DateTime? MinLastIndexedAtFilter { get; set; }

    public string DatasetNameFilter { get; set; }

}