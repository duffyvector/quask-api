using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface ILookupListsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetLookupListForViewDto> lookupLists, List<string> selectedColumns);
}