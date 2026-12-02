using vectorapp.Configuration;

using vectorapp.Enums;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Chat.Dtos;

namespace vectorapp.Chat.Importing.Dto;

[AutoMapTo(typeof(KnowledgeChunk))]
public class ImportKnowledgeChunkDto : ImportFromExcelDto
{
    public KnowledgeSourceType SourceType { get; set; }
    public string ChunkText { get; set; }
    public int ChunkIndex { get; set; }
    public int TokenCount { get; set; }
    public double EmbeddingVector { get; set; }
    public bool Inactive { get; set; }
    public DateTime LastIndexedAt { get; set; }
    public string DatasetName { get; set; }

    public Guid? DatasetId { get; set; }
}