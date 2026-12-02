using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Abp.Application.Services.Dto;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.AspNetCore.Mvc.Controllers;
using Abp.Authorization;
using vectorapp.Authorization;
using vectorapp.Scheduling;
using vectorapp.Scheduling.Dtos;

namespace vectorapp.Web.Controllers;

[AbpMvcAuthorize(AppPermissions.Pages_Scheduling)]
[Route("api/[controller]/[action]")]
public class AppointmentLocationController : AbpController
{
    private readonly IAppointmentLocationService _appointmentLocationService;
    private readonly ICountiesAppService _countiesAppService;
    private readonly IStoresAppService _storesAppService;

    public AppointmentLocationController(
        IAppointmentLocationService appointmentLocationService,
        ICountiesAppService countiesAppService,
        IStoresAppService storesAppService)
    {
        _appointmentLocationService = appointmentLocationService;
        _countiesAppService = countiesAppService;
        _storesAppService = storesAppService;
    }

    /// <summary>
    /// Get all active postal codes
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PostalCodeDto>>> GetPostalCodes()
    {
        var result = await _appointmentLocationService.GetPostalCodesAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get counties for a specific postal code
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<CountyDto>>> GetCounties(string postalCode)
    {
        var result = await _appointmentLocationService.GetCountiesForPostalCodeAsync(postalCode);
        return Ok(result);
    }

    /// <summary>
    /// Get stores for a specific county
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<StoreDto>>> GetStores(int countyId)
    {
        var result = await _appointmentLocationService.GetStoresForCountyAsync(countyId);
        return Ok(result);
    }

    /// <summary>
    /// Get complete appointment location data in one call
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<AppointmentLocationData>> GetAppointmentLocationData(AppointmentLocationSelectorInput input)
    {
        var result = await _appointmentLocationService.GetAppointmentLocationDataAsync(input);
        return Ok(result);
    }
}

