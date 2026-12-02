using vectorapp.Configuration;

using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration;

public class InvalidPromptExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportPromptDto>
{
    public async Task<FileDto> ExportToFile(List<ImportPromptDto> promptList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var prompt in promptList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", prompt.Exception},
                    {"UserPrompt", prompt.UserPrompt},
                    {"Command", prompt.Command},
                    {"ResultSet", prompt.ResultSet},
                    {"DatasetId", prompt.DatasetId},
                    {"DatasetName", prompt.DatasetName}
            });
        }

        return await CreateExcelPackageAsync("InvalidPromptImportList.xlsx", items);
    }
}