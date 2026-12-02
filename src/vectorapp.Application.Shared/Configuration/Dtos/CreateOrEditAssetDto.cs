using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditAssetDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(AssetConsts.MaxCategoryLength, MinimumLength = AssetConsts.MinCategoryLength)]
    public string Category { get; set; }

    [StringLength(AssetConsts.MaxNameLength, MinimumLength = AssetConsts.MinNameLength)]
    public string Name { get; set; }

    public Guid? Document { get; set; }

    public string DocumentToken { get; set; }

}