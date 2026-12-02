using System;
using System.Collections.Generic;
using Abp.Application.Services.Dto;

namespace vectorapp.Scheduling.Dtos;

public class PostalCodeDto : EntityDto<int>
{
    public string Code { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
}

public class CreateOrEditPostalCodeDto : EntityDto<int>
{
    public string Code { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
}

public class GetAllPostalCodesInput
{
    public string Filter { get; set; }
    public string PostalCodeFilter { get; set; }
    public string Sorting { get; set; }
    public int SkipCount { get; set; }
    public int MaxResultCount { get; set; }
}

public class GetAllPostalCodesForExcelInput
{
    public string Filter { get; set; }
    public string PostalCodeFilter { get; set; }
}
