using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IAssetsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetAssetForViewDto> assets, List<string> selectedColumns);
}