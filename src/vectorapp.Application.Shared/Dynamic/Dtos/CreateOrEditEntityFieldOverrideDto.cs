using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;

namespace vectorapp.Dynamic.Dtos;

public class CreateOrEditEntityFieldOverrideDto : EntityDto<Guid?>
{
    [Required]
    [StringLength(100)]
    public string EntityName { get; set; }

    [Required]
    [StringLength(100)]
    public string FieldName { get; set; }

    public bool? IsSearchableOverride { get; set; }

    public bool? IsFilterableOverride { get; set; }

    public bool? IsSortableOverride { get; set; }

    public bool? IsVisibleOverride { get; set; }

    public bool? IsSensitiveOverride { get; set; }
}