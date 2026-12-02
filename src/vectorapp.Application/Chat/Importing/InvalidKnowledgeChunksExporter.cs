using vectorapp.Configuration;

using vectorapp.Enums;

using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Chat.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Chat;

public class InvalidKnowledgeChunkExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportKnowledgeChunkDto>
{
    public async Task<FileDto> ExportToFile(List<ImportKnowledgeChunkDto> knowledgeChunkList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var knowledgeChunk in knowledgeChunkList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", knowledgeChunk.Exception},
                    {"SourceType", knowledgeChunk.SourceType},
                    {"ChunkText", knowledgeChunk.ChunkText},
                    {"ChunkIndex", knowledgeChunk.ChunkIndex},
                    {"TokenCount", knowledgeChunk.TokenCount},
                    {"EmbeddingVector", knowledgeChunk.EmbeddingVector},
                    {"Inactive", knowledgeChunk.Inactive},
                    {"LastIndexedAt", knowledgeChunk.LastIndexedAt},
                    {"DatasetId", knowledgeChunk.DatasetId},
                    {"DatasetName", knowledgeChunk.DatasetName}
            });
        }

        return await CreateExcelPackageAsync("InvalidKnowledgeChunkImportList.xlsx", items);
    }
}