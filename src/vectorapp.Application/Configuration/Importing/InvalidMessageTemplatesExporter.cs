using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration;

public class InvalidMessageTemplateExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportMessageTemplateDto>
{
    public async Task<FileDto> ExportToFile(List<ImportMessageTemplateDto> messageTemplateList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var messageTemplate in messageTemplateList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", messageTemplate.Exception},
                    {"Message", messageTemplate.Message},
                    {"Category", messageTemplate.Category},
                    {"Name", messageTemplate.Name},
                    {"Disabled", messageTemplate.Disabled}
            });
        }

        return await CreateExcelPackageAsync("InvalidMessageTemplateImportList.xlsx", items);
    }
}