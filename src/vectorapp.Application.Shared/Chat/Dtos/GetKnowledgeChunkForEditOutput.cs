using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Chat.Dtos;

public class GetKnowledgeChunkForEditOutput
{
    public CreateOrEditKnowledgeChunkDto KnowledgeChunk { get; set; }

    public string DatasetName { get; set; }

}