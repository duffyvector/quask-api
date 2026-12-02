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

namespace vectorapp.Configuration.Importing;

public class DatasetListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportDatasetDto>(localizationManager), IExcelDataReader<ImportDatasetDto>
{

    public async Task<List<ImportDatasetDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportDatasetDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var dataset = new ImportDatasetDto();

        try
        {
            dataset.Name = GetRequiredValueFromRowOrNull(row, nameof(dataset.Name));
            dataset.SystemPrompt = GetRequiredValueFromRowOrNull(row, nameof(dataset.SystemPrompt));
            dataset.ConnectionString = GetOptionalValueFromRowOrNull<string>(row, nameof(dataset.ConnectionString));
            dataset.ConnectionType = GetRequiredValueFromRowOrNull(row, nameof(dataset.ConnectionType));

        }
        catch (Exception exception)
        {
            dataset.Exception = exception.Message;
        }

        return dataset;
    }

}