using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Chat.Dtos;

public class GetAllKnowledgeChunksForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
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
    public Guid? DatasetIdFilter { get; set; }

}