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

public class ImportImportTemplatesToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    ImportTemplateListExcelDataReader dataReader,
    InvalidImportTemplateExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<ImportTemplate, Guid> importTemplateRepository,

    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportImportTemplateDto, ImportTemplateListExcelDataReader, InvalidImportTemplateExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToImportTemplateList";

    public override string SuccessMessageKey => "AllImportTemplatesSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportImportTemplateDto entity)
    {
        var importTemplate = objectMapper.Map<ImportTemplate>(entity);

        // Add your custom validation here.

        await importTemplateRepository.InsertAsync(importTemplate);
    }
}