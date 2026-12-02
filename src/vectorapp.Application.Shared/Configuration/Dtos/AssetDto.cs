using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class AssetDto : EntityDto<Guid>
{
    public string Category { get; set; }

    public string Name { get; set; }

    public Guid? Document { get; set; }

    public string DocumentFileName { get; set; }

}