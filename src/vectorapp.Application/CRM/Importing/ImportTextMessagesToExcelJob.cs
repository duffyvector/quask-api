using vectorapp.crm;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;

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

public class ImportTextMessagesToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    TextMessageListExcelDataReader dataReader,
    InvalidTextMessageExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<TextMessage, Guid> textMessageRepository,
    IRepository<CommunicationThread, Guid> _lookupCommunicationThreadRepository, IRepository<User, long> _lookupUserRepository, IRepository<MessageTemplate, Guid> _lookupMessageTemplateRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportTextMessageDto, TextMessageListExcelDataReader, InvalidTextMessageExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToTextMessageList";

    public override string SuccessMessageKey => "AllTextMessagesSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportTextMessageDto entity)
    {
        var textMessage = objectMapper.Map<TextMessage>(entity);

        if (entity.CommunicationThreadId.HasValue)
        {
            textMessage.CommunicationThreadFk = await _lookupCommunicationThreadRepository.GetAsync(entity.CommunicationThreadId.Value);
        }

        if (entity.SenderUserId.HasValue)
        {
            textMessage.SenderUserFk = await _lookupUserRepository.GetAsync(entity.SenderUserId.Value);
        }

        if (entity.MessageTemplateId.HasValue)
        {
            textMessage.MessageTemplateFk = await _lookupMessageTemplateRepository.GetAsync(entity.MessageTemplateId.Value);
        }

        // Add your custom validation here.

        await textMessageRepository.InsertAsync(textMessage);
    }
}