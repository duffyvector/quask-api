using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;

namespace vectorapp.Chat.Exporting;

public interface IKnowledgeChunksExcelExporter
{
    Task<FileDto> ExportToFile(List<GetKnowledgeChunkForViewDto> knowledgeChunks, List<string> selectedColumns);
}