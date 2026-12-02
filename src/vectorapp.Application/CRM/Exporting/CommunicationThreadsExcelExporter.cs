using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Abp.Runtime.Session;
using Abp.Timing.Timezone;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.Exporting;
using vectorapp.crm.Dtos;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.CRM.Exporting;

public class CommunicationThreadsExcelExporter(

                ITempFileCacheManager tempFileCacheManager,

                    IPropertyInfoHelper propertyInfoHelper
                )
             : MiniExcelExcelExporterBase
                (tempFileCacheManager)
            , ICommunicationThreadsExcelExporter
{

    private readonly IPropertyInfoHelper _propertyInfoHelper = propertyInfoHelper;

    public async Task<FileDto> ExportToFile(List<GetCommunicationThreadForViewDto> communicationThreads, List<string> selectedColumns)
    {

        selectedColumns ??= EntityExportHelper.GetEntityColumnNames<CommunicationThreadDto>();
        var items = new List<Dictionary<string, object>>();

        foreach (var communicationThreadForViewDto in communicationThreads)
        {
            var item = communicationThreadForViewDto.CommunicationThread;

            if (selectedColumns is { Count: 0 })
            {
                break;
            }

            var rowItem = new Dictionary<string, object>();

            foreach (var selectedColumn in selectedColumns)
            {
                // if the property is found, it will be added to the list of items
                if (typeof(CommunicationThreadDto).GetProperty(selectedColumn) is { } property)
                {
                    rowItem.Add(property.Name, _propertyInfoHelper.GetConvertedPropertyValue(property, item, HandleLists) ?? string.Empty);
                }
            }

            items.Add(rowItem);
        }

        return await CreateExcelPackageAsync("CommunicationThreadsList.xlsx", items);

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