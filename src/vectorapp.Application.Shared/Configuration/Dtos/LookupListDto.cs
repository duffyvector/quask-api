using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class LookupListDto : EntityDto<Guid>
{
    public string Code { get; set; }

    public string Name { get; set; }

    public bool AllowUserAdditions { get; set; }

    public int? MaxValueLength { get; set; }

    public string LookupValues { get; set; }

}