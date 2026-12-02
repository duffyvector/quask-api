using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Runtime.Session;
using Abp.Timing.Timezone;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.Exporting;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.Configuration.Exporting;

public class AssetReposExcelExporter(
					
                
				ITempFileCacheManager tempFileCacheManager,
            
                    IPropertyInfoHelper propertyInfoHelper
                )
             : MiniExcelExcelExporterBase
                (tempFileCacheManager)
            , IAssetReposExcelExporter
{
    
				
				private readonly IPropertyInfoHelper _propertyInfoHelper = propertyInfoHelper;
            

    public async Task<FileDto> ExportToFile(List<GetAssetRepoForViewDto> assetRepos, List<string> selectedColumns)
    {
        
                selectedColumns ??= EntityExportHelper.GetEntityColumnNames<AssetRepoDto>();
                var items = new List<Dictionary<string, object>>();

                foreach (var assetRepoForViewDto in assetRepos)
                {
                    var item = assetRepoForViewDto.AssetRepo;

                    if (selectedColumns is { Count: 0 })
                    {
                        break;
                    }

                    var rowItem = new Dictionary<string, object>();

                    foreach (var selectedColumn in selectedColumns)
                    {
                        // if the property is found, it will be added to the list of items
                        if (typeof(AssetRepoDto).GetProperty(selectedColumn) is { } property)
                        {
                            rowItem.Add(property.Name, _propertyInfoHelper.GetConvertedPropertyValue(property, item, HandleLists) ?? string.Empty);
                        }
                    }

                    items.Add(rowItem);
                }

                return await CreateExcelPackageAsync("AssetReposList.xlsx", items);
            
    }
    
    private static string? HandleLists(PropertyInfo property, object item)
                    {
                        var propertyType = property.PropertyType;
                        var value = property.GetValue(item);

                        if (value == null)
                        {
                            return null;
                        }

                        if (typeof(IEnumerable).IsAssignableFrom(propertyType) && propertyType != typeof(string))
                        {
                            return string.Join(", ", ((IEnumerable)value).Cast<object>());
                        }

                        return JsonSerializer.Serialize(value);
                    }
            
}

