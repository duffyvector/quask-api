using vectorapp.Configuration;

using vectorapp.Enums;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Uow;
using Abp.IdentityFramework;
using Abp.Extensions;
using Abp.ObjectMapping;
using Abp.Domain.Repositories;
using Microsoft.AspNetCore.Identity;
using vectorapp.Chat.Importing.Dto;
using vectorapp.Chat.Dtos;
using vectorapp.DataImporting.Excel;
using vectorapp.Notifications;
using vectorapp.Storage;
using System;
using Abp.UI;

namespace vectorapp.Chat;

public class ImportKnowledgeChunksToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    KnowledgeChunkListExcelDataReader dataReader,
    InvalidKnowledgeChunkExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<KnowledgeChunk> knowledgeChunkRepository,
    IRepository<Dataset, Guid> _lookupDatasetRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportKnowledgeChunkDto, KnowledgeChunkListExcelDataReader, InvalidKnowledgeChunkExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToKnowledgeChunkList";

    public override string SuccessMessageKey => "AllKnowledgeChunksSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportKnowledgeChunkDto entity)
    {
        var knowledgeChunk = objectMapper.Map<KnowledgeChunk>(entity);

        if (entity.DatasetId.HasValue)
        {
            knowledgeChunk.DatasetFk = await _lookupDatasetRepository.GetAsync(entity.DatasetId.Value);
        }

        // Add your custom validation here.

        await knowledgeChunkRepository.InsertAsync(knowledgeChunk);
    }
}