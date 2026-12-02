using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;

namespace vectorapp.Chat.Exporting;

public interface IChatMessagesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetChatMessageForViewDto> chatMessages, List<string> selectedColumns);
}