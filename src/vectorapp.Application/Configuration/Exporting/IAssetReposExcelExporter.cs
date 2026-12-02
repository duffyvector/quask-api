using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IAssetReposExcelExporter
{
    Task<FileDto> ExportToFile(List<GetAssetRepoForViewDto> assetRepos, List<string> selectedColumns);
}
