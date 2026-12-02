using vectorapp.Configuration;

using vectorapp.Enums;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Text;
using Abp.Localization;
using Abp.Localization.Sources;
using System.Linq;
using System.Threading.Tasks;
using Abp.Collections.Extensions;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Chat.Importing.Dto;

namespace vectorapp.Chat;

public class KnowledgeChunkListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportKnowledgeChunkDto>(localizationManager), IExcelDataReader<ImportKnowledgeChunkDto>
{

    public async Task<List<ImportKnowledgeChunkDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportKnowledgeChunkDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var knowledgeChunk = new ImportKnowledgeChunkDto();

        try
        {
            knowledgeChunk.ChunkText = GetRequiredValueFromRowOrNull(row, nameof(knowledgeChunk.ChunkText));
            knowledgeChunk.ChunkIndex = Convert.ToInt32(GetOptionalValueFromRowOrNull<int>(row, nameof(knowledgeChunk.ChunkIndex)));
            knowledgeChunk.TokenCount = Convert.ToInt32(GetOptionalValueFromRowOrNull<int>(row, nameof(knowledgeChunk.TokenCount)));
            knowledgeChunk.EmbeddingVector = Convert.ToDouble(GetOptionalValueFromRowOrNull<double>(row, nameof(knowledgeChunk.EmbeddingVector)));
            knowledgeChunk.Inactive = Convert.ToBoolean(GetOptionalValueFromRowOrNull<bool>(row, nameof(knowledgeChunk.Inactive)));
            knowledgeChunk.LastIndexedAt = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(knowledgeChunk.LastIndexedAt)));

            knowledgeChunk.DatasetId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(knowledgeChunk.DatasetId)));

        }
        catch (Exception exception)
        {
            knowledgeChunk.Exception = exception.Message;
        }

        return knowledgeChunk;
    }

}