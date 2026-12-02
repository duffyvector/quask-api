using vectorapp.Chat;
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

public class InvalidChatMessageExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportChatMessageDto>
{
    public async Task<FileDto> ExportToFile(List<ImportChatMessageDto> chatMessageList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var chatMessage in chatMessageList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", chatMessage.Exception},
                    {"StateAtSend", chatMessage.StateAtSend},
                    {"Content", chatMessage.Content},
                    {"MessageRole", chatMessage.MessageRole},
                    {"ChatSessionId", chatMessage.ChatSessionId},
                    {"ChatSessionName", chatMessage.ChatSessionName},
                    {"DatasetId", chatMessage.DatasetId},
                    {"DatasetName", chatMessage.DatasetName}
            });
        }

        return await CreateExcelPackageAsync("InvalidChatMessageImportList.xlsx", items);
    }
}