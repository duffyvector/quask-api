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

public class AssetListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportAssetDto>(localizationManager), IExcelDataReader<ImportAssetDto>
{

    public async Task<List<ImportAssetDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportAssetDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var asset = new ImportAssetDto();

        try
        {
            asset.Category = GetRequiredValueFromRowOrNull(row, nameof(asset.Category));
            asset.Name = GetOptionalValueFromRowOrNull<string>(row, nameof(asset.Name));

        }
        catch (Exception exception)
        {
            asset.Exception = exception.Message;
        }

        return asset;
    }

}