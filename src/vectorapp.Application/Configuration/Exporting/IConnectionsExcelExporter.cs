using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IConnectionsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetConnectionForViewDto> connections, List<string> selectedColumns);
}