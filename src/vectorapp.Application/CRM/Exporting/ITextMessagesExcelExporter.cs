using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.CRM.Exporting;

public interface ITextMessagesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetTextMessageForViewDto> textMessages, List<string> selectedColumns);
}