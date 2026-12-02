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

public class ImportTemplateListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportImportTemplateDto>(localizationManager), IExcelDataReader<ImportImportTemplateDto>
{

    public async Task<List<ImportImportTemplateDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportImportTemplateDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var importTemplate = new ImportImportTemplateDto();

        try
        {
            importTemplate.Name = GetRequiredValueFromRowOrNull(row, nameof(importTemplate.Name));
            importTemplate.Description = GetOptionalValueFromRowOrNull<string>(row, nameof(importTemplate.Description));
            importTemplate.FileType = GetRequiredValueFromRowOrNull(row, nameof(importTemplate.FileType));
            importTemplate.TargetTableName = GetRequiredValueFromRowOrNull(row, nameof(importTemplate.TargetTableName));
            importTemplate.ImportStrategy = GetRequiredValueFromRowOrNull(row, nameof(importTemplate.ImportStrategy));
            importTemplate.Active = Convert.ToBoolean(GetOptionalValueFromRowOrNull<bool>(row, nameof(importTemplate.Active)));

        }
        catch (Exception exception)
        {
            importTemplate.Exception = exception.Message;
        }

        return importTemplate;
    }

}