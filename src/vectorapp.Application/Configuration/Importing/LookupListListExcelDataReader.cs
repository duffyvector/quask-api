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

public class LookupListListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportLookupListDto>(localizationManager), IExcelDataReader<ImportLookupListDto>
{

    public async Task<List<ImportLookupListDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportLookupListDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var lookupList = new ImportLookupListDto();

        try
        {
            lookupList.Code = GetRequiredValueFromRowOrNull(row, nameof(lookupList.Code));
            lookupList.Name = GetOptionalValueFromRowOrNull<string>(row, nameof(lookupList.Name));
            lookupList.AllowUserAdditions = Convert.ToBoolean(GetOptionalValueFromRowOrNull<bool>(row, nameof(lookupList.AllowUserAdditions)));
            lookupList.LookupValues = GetOptionalValueFromRowOrNull<string>(row, nameof(lookupList.LookupValues));

        }
        catch (Exception exception)
        {
            lookupList.Exception = exception.Message;
        }

        return lookupList;
    }

}