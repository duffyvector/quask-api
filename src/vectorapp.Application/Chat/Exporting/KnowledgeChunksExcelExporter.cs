using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Abp.Runtime.Session;
using Abp.Timing.Timezone;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.Exporting;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Chat.Exporting;

public class KnowledgeChunksExcelExporter(

                ITempFileCacheManager tempFileCacheManager,

                    IPropertyInfoHelper propertyInfoHelper
                )
             : MiniExcelExcelExporterBase
                (tempFileCacheManager)
            , IKnowledgeChunksExcelExporter
{

    private readonly IPropertyInfoHelper _propertyInfoHelper = propertyInfoHelper;

    public async Task<FileDto> ExportToFile(List<GetKnowledgeChunkForViewDto> knowledgeChunks, List<string> selectedColumns)
    {

        selectedColumns ??= EntityExportHelper.GetEntityColumnNames<KnowledgeChunkDto>();
        var items = new List<Dictionary<string, object>>();

        foreach (var knowledgeChunkForViewDto in knowledgeChunks)
        {
            var item = knowledgeChunkForViewDto.KnowledgeChunk;

            if (selectedColumns is { Count: 0 })
            {
                break;
            }

            var rowItem = new Dictionary<string, object>();

            foreach (var selectedColumn in selectedColumns)
            {
                // if the property is found, it will be added to the list of items
                if (typeof(KnowledgeChunkDto).GetProperty(selectedColumn) is { } property)
                {
                    rowItem.Add(property.Name, _propertyInfoHelper.GetConvertedPropertyValue(property, item, HandleLists) ?? string.Empty);
                }
            }

            items.Add(rowItem);
        }

        return await CreateExcelPackageAsync("KnowledgeChunksList.xlsx", items);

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