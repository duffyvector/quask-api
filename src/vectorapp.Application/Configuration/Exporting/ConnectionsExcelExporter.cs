using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Abp.Runtime.Session;
using Abp.Timing.Timezone;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.Exporting;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration.Exporting;

public class ConnectionsExcelExporter(

                ITempFileCacheManager tempFileCacheManager,

                    IPropertyInfoHelper propertyInfoHelper
                )
             : MiniExcelExcelExporterBase
                (tempFileCacheManager)
            , IConnectionsExcelExporter
{

    private readonly IPropertyInfoHelper _propertyInfoHelper = propertyInfoHelper;

    public async Task<FileDto> ExportToFile(List<GetConnectionForViewDto> connections, List<string> selectedColumns)
    {

        selectedColumns ??= EntityExportHelper.GetEntityColumnNames<ConnectionDto>();
        var items = new List<Dictionary<string, object>>();

        foreach (var connectionForViewDto in connections)
        {
            var item = connectionForViewDto.Connection;

            if (selectedColumns is { Count: 0 })
            {
                break;
            }

            var rowItem = new Dictionary<string, object>();

            foreach (var selectedColumn in selectedColumns)
            {
                // if the property is found, it will be added to the list of items
                if (typeof(ConnectionDto).GetProperty(selectedColumn) is { } property)
                {
                    rowItem.Add(property.Name, _propertyInfoHelper.GetConvertedPropertyValue(property, item, HandleLists) ?? string.Empty);
                }
            }

            items.Add(rowItem);
        }

        return await CreateExcelPackageAsync("ConnectionsList.xlsx", items);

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