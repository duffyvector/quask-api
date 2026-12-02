using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IMessageTemplatesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetMessageTemplateForViewDto> messageTemplates, List<string> selectedColumns);
}