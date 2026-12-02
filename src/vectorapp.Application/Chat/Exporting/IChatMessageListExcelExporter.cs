using System.Collections.Generic;
using System.Threading.Tasks;
using Abp;
using vectorapp.Chat.Dto;
using vectorapp.Dto;

namespace vectorapp.Chat.Exporting;

public interface IChatMessageListExcelExporter
{
    Task<FileDto> ExportToFile(UserIdentifier user, List<ChatMessageExportDto> messages);
}