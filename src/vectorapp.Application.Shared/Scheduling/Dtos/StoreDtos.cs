using System;
using System.Collections.Generic;
using Abp.Application.Services.Dto;

namespace vectorapp.Scheduling.Dtos;

public class StoreDto : EntityDto<int>
{
    public int CountyId { get; set; }
    public string CountyName { get; set; }
    public string PostalCode { get; set; }
    public string State { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsActive { get; set; }
    public string Description { get; set; }
}

public class CreateOrEditStoreDto : EntityDto<int>
{
    public int CountyId { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsActive { get; set; }
    public string Description { get; set; }
}

public class GetAllStoresInput
{
    public string Filter { get; set; }
    public string StoreNameFilter { get; set; }
    public int? CountyIdFilter { get; set; }
    public string Sorting { get; set; }
    public int SkipCount { get; set; }
    public int MaxResultCount { get; set; }
}

public class GetAllStoresForExcelInput
{
    public string Filter { get; set; }
    public string StoreNameFilter { get; set; }
    public int? CountyIdFilter { get; set; }
}

public class GetStoresByCountyInput
{
    public int CountyId { get; set; }
}

public class AppointmentLocationSelectorInput
{
    public string PostalCode { get; set; }
    public int? CountyId { get; set; }
    public int? StoreId { get; set; }
}
