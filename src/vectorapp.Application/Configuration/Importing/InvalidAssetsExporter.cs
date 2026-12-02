using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration;

public class InvalidAssetExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportAssetDto>
{
    public async Task<FileDto> ExportToFile(List<ImportAssetDto> assetList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var asset in assetList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", asset.Exception},
                    {"Category", asset.Category},
                    {"Name", asset.Name}
            });
        }

        return await CreateExcelPackageAsync("InvalidAssetImportList.xlsx", items);
    }
}