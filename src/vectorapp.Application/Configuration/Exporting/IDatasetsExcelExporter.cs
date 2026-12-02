using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IDatasetsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetDatasetForViewDto> datasets, List<string> selectedColumns);
}