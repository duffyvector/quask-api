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

public class PromptsExcelExporter : MiniExcelExcelExporterBase, IPromptsExcelExporter
{
    private readonly ITimeZoneConverter _timeZoneConverter;
    private readonly IAbpSession _abpSession;
    private readonly IPropertyInfoHelper _propertyInfoHelper;

    public PromptsExcelExporter(
        ITimeZoneConverter timeZoneConverter,
        IAbpSession abpSession,
        ITempFileCacheManager tempFileCacheManager, IPropertyInfoHelper propertyInfoHelper) :
base(tempFileCacheManager)
    {
        _timeZoneConverter = timeZoneConverter;
        _abpSession = abpSession;
        _propertyInfoHelper = propertyInfoHelper;
    }

    public async Task<FileDto> ExportToFile(List<GetPromptForViewDto> prompts, List<string> selectedColumns)
    {

        var items = new List<Dictionary<string, object>>();

        foreach (var promptForViewDto in prompts)
        {
            var item = promptForViewDto.Prompt;

            if (selectedColumns is { Count: 0 })
            {
                break;
            }

            var rowItem = new Dictionary<string, object>();

            foreach (var selectedColumn in selectedColumns)
            {
                // if the property is found, it will be added to the list of items
                if (typeof(PromptDto).GetProperty(selectedColumn) is { } property)
                {
                    rowItem.Add(property.Name, _propertyInfoHelper.GetConvertedPropertyValue(property, item, HandleLists) ?? string.Empty);
                }
            }

            items.Add(rowItem);
        }

        return await CreateExcelPackageAsync("PromptsList.xlsx", items);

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