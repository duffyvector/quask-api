using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IExportJobExecutionsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetExportJobExecutionForViewDto> exportJobExecutions, List<string> selectedColumns);
}