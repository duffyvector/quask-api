using Abp.Application.Services.Dto;

namespace vectorapp.Dynamic.Dtos;

public class GetAllEntityFieldOverridesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string EntityNameFilter { get; set; }

    public string FieldNameFilter { get; set; }

    public int? IsSearchableOverrideFilter { get; set; }

    public int? IsFilterableOverrideFilter { get; set; }

    public int? IsSortableOverrideFilter { get; set; }

    public int? IsVisibleOverrideFilter { get; set; }

    public int? IsSensitiveOverrideFilter { get; set; }
}