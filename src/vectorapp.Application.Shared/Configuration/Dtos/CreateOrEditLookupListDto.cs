using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditLookupListDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(LookupListConsts.MaxCodeLength, MinimumLength = LookupListConsts.MinCodeLength)]
    public string Code { get; set; }

    [StringLength(LookupListConsts.MaxNameLength, MinimumLength = LookupListConsts.MinNameLength)]
    public string Name { get; set; }

    public bool AllowUserAdditions { get; set; }

    [Range(LookupListConsts.MinMaxValueLength, LookupListConsts.MaxMaxValueLength)]
    public int? MaxValueLength { get; set; }

    public string LookupValues { get; set; }

}