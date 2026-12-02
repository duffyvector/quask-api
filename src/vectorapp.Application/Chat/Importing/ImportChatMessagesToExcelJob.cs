using vectorapp.Chat;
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

public class ImportChatMessagesToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    ChatMessageListExcelDataReader dataReader,
    InvalidChatMessageExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<ChatMessage, Guid> chatMessageRepository,
    IRepository<ChatSession, Guid> _lookupChatSessionRepository, IRepository<Dataset, Guid> _lookupDatasetRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportChatMessageDto, ChatMessageListExcelDataReader, InvalidChatMessageExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToChatMessageList";

    public override string SuccessMessageKey => "AllChatMessagesSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportChatMessageDto entity)
    {
        var chatMessage = objectMapper.Map<ChatMessage>(entity);

        if (entity.ChatSessionId.HasValue)
        {
            chatMessage.ChatSessionFk = await _lookupChatSessionRepository.GetAsync(entity.ChatSessionId.Value);
        }

        if (entity.DatasetId.HasValue)
        {
            chatMessage.DatasetFk = await _lookupDatasetRepository.GetAsync(entity.DatasetId.Value);
        }

        // Add your custom validation here.

        await chatMessageRepository.InsertAsync(chatMessage);
    }
}