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

public class ConnectionListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportConnectionDto>(localizationManager), IExcelDataReader<ImportConnectionDto>
{

    public async Task<List<ImportConnectionDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportConnectionDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var connection = new ImportConnectionDto();

        try
        {
            connection.Name = GetOptionalValueFromRowOrNull<string>(row, nameof(connection.Name));
            connection.Configuration = GetOptionalValueFromRowOrNull<string>(row, nameof(connection.Configuration));
            connection.ConnectionType = GetOptionalValueFromRowOrNull<string>(row, nameof(connection.ConnectionType));

        }
        catch (Exception exception)
        {
            connection.Exception = exception.Message;
        }

        return connection;
    }

}