using vectorapp.Configuration;
using vectorapp.crm;
using vectorapp.crm;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Uow;
using Abp.IdentityFramework;
using Abp.Extensions;
using Abp.ObjectMapping;
using Abp.Domain.Repositories;
using Microsoft.AspNetCore.Identity;
using vectorapp.crm.Importing.Dto;
using vectorapp.crm.Dtos;
using vectorapp.DataImporting.Excel;
using vectorapp.Notifications;
using vectorapp.Storage;
using System;
using Abp.UI;

namespace vectorapp.crm;

public class ImportCommunicationThreadsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    CommunicationThreadListExcelDataReader dataReader,
    InvalidCommunicationThreadExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<CommunicationThread, Guid> communicationThreadRepository,
    IRepository<MessageTemplate, Guid> _lookupMessageTemplateRepository, IRepository<Contact, Guid> _lookupContactRepository, IRepository<ContactInformation, Guid> _lookupContactInformationRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportCommunicationThreadDto, CommunicationThreadListExcelDataReader, InvalidCommunicationThreadExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToCommunicationThreadList";

    public override string SuccessMessageKey => "AllCommunicationThreadsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportCommunicationThreadDto entity)
    {
        var communicationThread = objectMapper.Map<CommunicationThread>(entity);

        if (entity.MessageTemplateId.HasValue)
        {
            communicationThread.MessageTemplateFk = await _lookupMessageTemplateRepository.GetAsync(entity.MessageTemplateId.Value);
        }

        if (entity.ContactId.HasValue)
        {
            communicationThread.ContactFk = await _lookupContactRepository.GetAsync(entity.ContactId.Value);
        }

        if (entity.ContactInformationId.HasValue)
        {
            communicationThread.ContactInformationFk = await _lookupContactInformationRepository.GetAsync(entity.ContactInformationId.Value);
        }

        // Add your custom validation here.

        await communicationThreadRepository.InsertAsync(communicationThread);
    }
}