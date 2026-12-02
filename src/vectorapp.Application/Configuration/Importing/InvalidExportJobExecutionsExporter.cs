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

public class InvalidExportJobExecutionExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportExportJobExecutionDto>
{
    public async Task<FileDto> ExportToFile(List<ImportExportJobExecutionDto> exportJobExecutionList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var exportJobExecution in exportJobExecutionList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", exportJobExecution.Exception},
                    {"Status", exportJobExecution.Status},
                    {"ExecutedAt", exportJobExecution.ExecutedAt},
                    {"CompletedAt", exportJobExecution.CompletedAt},
                    {"DurationMillisectonds", exportJobExecution.DurationMillisectonds},
                    {"RowsProcessed", exportJobExecution.RowsProcessed},
                    {"RowsExported", exportJobExecution.RowsExported},
                    {"ErrorMessage", exportJobExecution.ErrorMessage},
                    {"LogDetails", exportJobExecution.LogDetails},
                    {"ExportJobId", exportJobExecution.ExportJobId},
                    {"ExportJobName", exportJobExecution.ExportJobName}
            });
        }

        return await CreateExcelPackageAsync("InvalidExportJobExecutionImportList.xlsx", items);
    }
}