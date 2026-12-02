using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.CRM.Exporting;

public interface ITextMessageOutboxesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetTextMessageOutboxForViewDto> textMessageOutboxes, List<string> selectedColumns);
}
