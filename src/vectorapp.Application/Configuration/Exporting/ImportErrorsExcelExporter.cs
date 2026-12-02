using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Abp.Runtime.Session;
using Abp.Timing.Timezone;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration.Exporting;

public class ImportErrorsExcelExporter : MiniExcelExcelExporterBase, IImportErrorsExcelExporter
{
    private readonly ITimeZoneConverter _timeZoneConverter;
    private readonly IAbpSession _abpSession;
    private readonly IPropertyInfoHelper _propertyInfoHelper;

    public ImportErrorsExcelExporter(
        ITimeZoneConverter timeZoneConverter,
        IAbpSession abpSession,
        ITempFileCacheManager tempFileCacheManager, IPropertyInfoHelper propertyInfoHelper) :
base(tempFileCacheManager)
    {
        _timeZoneConverter = timeZoneConverter;
        _abpSession = abpSession;
        _propertyInfoHelper = propertyInfoHelper;
    }

    public async Task<FileDto> ExportToFile(List<GetImportErrorForViewDto> importErrors, List<string> selectedColumns)
    {

        var items = new List<Dictionary<string, object>>();

        foreach (var importErrorForViewDto in importErrors)
        {
            var item = importErrorForViewDto.ImportError;

            if (selectedColumns is { Count: 0 })
            {
                break;
            }

            var rowItem = new Dictionary<string, object>();

            foreach (var selectedColumn in selectedColumns)
            {
                // if the property is found, it will be added to the list of items
                if (typeof(ImportErrorDto).GetProperty(selectedColumn) is { } property)
                {
                    rowItem.Add(property.Name, _propertyInfoHelper.GetConvertedPropertyValue(property, item, HandleLists) ?? string.Empty);
                }
            }

            items.Add(rowItem);
        }

        return await CreateExcelPackageAsync("ImportErrorsList.xlsx", items);

    }

    private static string? HandleLists(PropertyInfo property, object item)
    {
        var propertyType = property.PropertyType;

        if (!typeof(IEnumerable).IsAssignableFrom(propertyType) &&
            !propertyType.IsGenericType &&
            propertyType.GetGenericTypeDefinition() != typeof(List<>))
        {
        }

        var genericType = propertyType.GetGenericArguments()[0];

        // You can change the way the list is handled here
        return string.Empty;
    }

}