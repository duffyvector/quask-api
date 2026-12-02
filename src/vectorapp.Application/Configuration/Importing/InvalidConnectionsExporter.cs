using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration;

public class InvalidConnectionExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportConnectionDto>
{
    public async Task<FileDto> ExportToFile(List<ImportConnectionDto> connectionList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var connection in connectionList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", connection.Exception},
                    {"Name", connection.Name},
                    {"Configuration", connection.Configuration},
                    {"ConnectionType", connection.ConnectionType}
            });
        }

        return await CreateExcelPackageAsync("InvalidConnectionImportList.xlsx", items);
    }
}