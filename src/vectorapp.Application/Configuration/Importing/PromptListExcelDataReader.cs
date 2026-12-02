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

public class PromptListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportPromptDto>(localizationManager), IExcelDataReader<ImportPromptDto>
{

    public async Task<List<ImportPromptDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportPromptDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var prompt = new ImportPromptDto();

        try
        {
            prompt.UserPrompt = GetRequiredValueFromRowOrNull(row, nameof(prompt.UserPrompt));
            prompt.Command = GetOptionalValueFromRowOrNull<string>(row, nameof(prompt.Command));
            prompt.ResultSet = GetOptionalValueFromRowOrNull<string>(row, nameof(prompt.ResultSet));

            prompt.DatasetId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(prompt.DatasetId)));

        }
        catch (Exception exception)
        {
            prompt.Exception = exception.Message;
        }

        return prompt;
    }

}