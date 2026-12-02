using vectorapp.Configuration;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Text;
using Abp.Localization;
using Abp.Localization.Sources;
using System.Linq;
using System.Threading.Tasks;
using Abp.Collections.Extensions;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Importing.Dto;

namespace vectorapp.Configuration;

public class ExportJobExecutionListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportExportJobExecutionDto>(localizationManager), IExcelDataReader<ImportExportJobExecutionDto>
{

    public async Task<List<ImportExportJobExecutionDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportExportJobExecutionDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var exportJobExecution = new ImportExportJobExecutionDto();

        try
        {
            exportJobExecution.Status = GetRequiredValueFromRowOrNull(row, nameof(exportJobExecution.Status));
            exportJobExecution.ExecutedAt = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(exportJobExecution.ExecutedAt)));
            exportJobExecution.CompletedAt = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(exportJobExecution.CompletedAt)));
            exportJobExecution.DurationMillisectonds = Convert.ToInt64(GetOptionalValueFromRowOrNull<long>(row, nameof(exportJobExecution.DurationMillisectonds)));
            exportJobExecution.RowsProcessed = Convert.ToInt64(GetOptionalValueFromRowOrNull<long>(row, nameof(exportJobExecution.RowsProcessed)));
            exportJobExecution.RowsExported = Convert.ToInt64(GetOptionalValueFromRowOrNull<long>(row, nameof(exportJobExecution.RowsExported)));
            exportJobExecution.ErrorMessage = GetOptionalValueFromRowOrNull<string>(row, nameof(exportJobExecution.ErrorMessage));
            exportJobExecution.LogDetails = GetOptionalValueFromRowOrNull<string>(row, nameof(exportJobExecution.LogDetails));

            exportJobExecution.ExportJobId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(exportJobExecution.ExportJobId)));

        }
        catch (Exception exception)
        {
            exportJobExecution.Exception = exception.Message;
        }

        return exportJobExecution;
    }

}