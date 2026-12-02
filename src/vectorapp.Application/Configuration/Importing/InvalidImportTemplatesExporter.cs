using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration;

public class InvalidImportTemplateExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportImportTemplateDto>
{
    public async Task<FileDto> ExportToFile(List<ImportImportTemplateDto> importTemplateList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var importTemplate in importTemplateList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", importTemplate.Exception},
                    {"Name", importTemplate.Name},
                    {"Description", importTemplate.Description},
                    {"FileType", importTemplate.FileType},
                    {"TargetTableName", importTemplate.TargetTableName},
                    {"ImportStrategy", importTemplate.ImportStrategy},
                    {"Active", importTemplate.Active}
            });
        }

        return await CreateExcelPackageAsync("InvalidImportTemplateImportList.xlsx", items);
    }
}