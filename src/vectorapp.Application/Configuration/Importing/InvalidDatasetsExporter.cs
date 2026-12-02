using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration.Importing;

public class InvalidDatasetExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportDatasetDto>
{
    public async Task<FileDto> ExportToFile(List<ImportDatasetDto> datasetList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var dataset in datasetList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", dataset.Exception},
                    {"Name", dataset.Name},
                    {"SystemPrompt", dataset.SystemPrompt},
                    {"ConnectionString", dataset.ConnectionString},
                    {"ConnectionType", dataset.ConnectionType}
            });
        }

        return await CreateExcelPackageAsync("InvalidDatasetImportList.xlsx", items);
    }
}