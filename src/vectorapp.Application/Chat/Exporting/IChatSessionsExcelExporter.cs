using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;

namespace vectorapp.Chat.Exporting;

public interface IChatSessionsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetChatSessionForViewDto> chatSessions, List<string> selectedColumns);
}