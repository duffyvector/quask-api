using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IImportErrorsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetImportErrorForViewDto> importErrors, List<string> selectedColumns);
}