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

public class MessageTemplateListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportMessageTemplateDto>(localizationManager), IExcelDataReader<ImportMessageTemplateDto>
{

    public async Task<List<ImportMessageTemplateDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportMessageTemplateDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var messageTemplate = new ImportMessageTemplateDto();

        try
        {
            messageTemplate.Message = GetRequiredValueFromRowOrNull(row, nameof(messageTemplate.Message));
            messageTemplate.Category = GetRequiredValueFromRowOrNull(row, nameof(messageTemplate.Category));
            messageTemplate.Name = GetRequiredValueFromRowOrNull(row, nameof(messageTemplate.Name));
            messageTemplate.Disabled = Convert.ToBoolean(GetOptionalValueFromRowOrNull<bool>(row, nameof(messageTemplate.Disabled)));

        }
        catch (Exception exception)
        {
            messageTemplate.Exception = exception.Message;
        }

        return messageTemplate;
    }

}