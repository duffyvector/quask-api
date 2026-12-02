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

public class ImportMessageTemplatesToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    MessageTemplateListExcelDataReader dataReader,
    InvalidMessageTemplateExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<MessageTemplate, Guid> messageTemplateRepository,

    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportMessageTemplateDto, MessageTemplateListExcelDataReader, InvalidMessageTemplateExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToMessageTemplateList";

    public override string SuccessMessageKey => "AllMessageTemplatesSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportMessageTemplateDto entity)
    {
        var messageTemplate = objectMapper.Map<MessageTemplate>(entity);

        // Add your custom validation here.

        await messageTemplateRepository.InsertAsync(messageTemplate);
    }
}