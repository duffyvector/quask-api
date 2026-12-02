
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Uow;
using Abp.IdentityFramework;
using Abp.Extensions;
using Abp.ObjectMapping;
using Abp.Domain.Repositories;
using Microsoft.AspNetCore.Identity;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.DataImporting.Excel;
using vectorapp.Notifications;
using vectorapp.Storage;
using System;
using Abp.UI;

namespace vectorapp.Configuration;

public class ImportPromptsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    PromptListExcelDataReader dataReader,
    InvalidPromptExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<Prompt, Guid> promptRepository,
    IRepository<Dataset, Guid> _lookup_datasetRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportPromptDto, PromptListExcelDataReader, InvalidPromptExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToPromptList";

    public override string SuccessMessageKey => "AllPromptsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportPromptDto entity)
    {
        var prompt = objectMapper.Map<Prompt>(entity);

        if (entity.DatasetId.HasValue)
        {
            prompt.DatasetFk = await _lookup_datasetRepository.GetAsync(entity.DatasetId.Value);
        }

        // Add your custom validation here.

        await promptRepository.InsertAsync(prompt);
    }
}