using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration;

public class InvalidLookupListExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportLookupListDto>
{
    public async Task<FileDto> ExportToFile(List<ImportLookupListDto> lookupListList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var lookupList in lookupListList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", lookupList.Exception},
                    {"Code", lookupList.Code},
                    {"Name", lookupList.Name},
                    {"AllowUserAdditions", lookupList.AllowUserAdditions},
                    {"LookupValues", lookupList.LookupValues}
            });
        }

        return await CreateExcelPackageAsync("InvalidLookupListImportList.xlsx", items);
    }
}