using System;
using System.Collections.Generic;
using Abp.Application.Services.Dto;

namespace vectorapp.Scheduling.Dtos;

public class CountyDto : EntityDto<int>
{
    public string PostalCode { get; set; }
    public string Name { get; set; }
    public string State { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
}

public class CreateOrEditCountyDto : EntityDto<int>
{
    public string PostalCode { get; set; }
    public string Name { get; set; }
    public string State { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
}

public class GetAllCountiesInput
{
    public string Filter { get; set; }
    public string CountyNameFilter { get; set; }
    public string PostalCodeFilter { get; set; }
    public string Sorting { get; set; }
    public int SkipCount { get; set; }
    public int MaxResultCount { get; set; }
}

public class GetAllCountiesForExcelInput
{
    public string Filter { get; set; }
    public string CountyNameFilter { get; set; }
    public string PostalCodeFilter { get; set; }
}

public class GetCountiesByPostalCodeInput
{
    public string PostalCode { get; set; }
}
