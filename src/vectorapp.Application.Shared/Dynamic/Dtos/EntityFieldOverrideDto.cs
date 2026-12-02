using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Dynamic.Dtos;

public class EntityFieldOverrideDto : EntityDto<Guid>
{
    public string EntityName { get; set; }

    public string FieldName { get; set; }

    public bool? IsSearchableOverride { get; set; }

    public bool? IsFilterableOverride { get; set; }

    public bool? IsSortableOverride { get; set; }

    public bool? IsVisibleOverride { get; set; }

    public bool? IsSensitiveOverride { get; set; }
}