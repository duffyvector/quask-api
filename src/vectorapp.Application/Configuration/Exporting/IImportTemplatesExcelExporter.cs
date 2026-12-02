using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IImportTemplatesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetImportTemplateForViewDto> importTemplates, List<string> selectedColumns);
}