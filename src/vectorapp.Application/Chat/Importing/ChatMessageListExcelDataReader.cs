using vectorapp.Chat;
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

public class ChatMessageListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportChatMessageDto>(localizationManager), IExcelDataReader<ImportChatMessageDto>
{

    public async Task<List<ImportChatMessageDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportChatMessageDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var chatMessage = new ImportChatMessageDto();

        try
        {
            chatMessage.Content = GetOptionalValueFromRowOrNull<string>(row, nameof(chatMessage.Content));
            chatMessage.MessageRole = GetRequiredValueFromRowOrNull(row, nameof(chatMessage.MessageRole));

            chatMessage.ChatSessionId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(chatMessage.ChatSessionId)));
            chatMessage.DatasetId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(chatMessage.DatasetId)));

        }
        catch (Exception exception)
        {
            chatMessage.Exception = exception.Message;
        }

        return chatMessage;
    }

}