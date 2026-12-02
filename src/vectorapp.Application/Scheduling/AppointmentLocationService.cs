using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Scheduling.Dtos;

namespace vectorapp.Scheduling;

public interface IAppointmentLocationService : IApplicationService
{
    /// <summary>
    /// Get all distinct postal codes from counties
    /// </summary>
    Task<List<PostalCodeDto>> GetPostalCodesAsync();

    /// <summary>
    /// Get counties for a selected postal code
    /// </summary>
    Task<List<CountyDto>> GetCountiesForPostalCodeAsync(string postalCode);

    /// <summary>
    /// Get stores for a selected county
    /// </summary>
    Task<List<StoreDto>> GetStoresForCountyAsync(int countyId);

    /// <summary>
    /// Get complete appointment location information (all in one call)
    /// </summary>
    Task<AppointmentLocationData> GetAppointmentLocationDataAsync(AppointmentLocationSelectorInput input);
}

public class AppointmentLocationData
{
    public PostalCodeDto SelectedPostalCode { get; set; }
    public CountyDto SelectedCounty { get; set; }
    public StoreDto SelectedStore { get; set; }
    public List<PostalCodeDto> AvailablePostalCodes { get; set; }
    public List<CountyDto> AvailableCounties { get; set; }
    public List<StoreDto> AvailableStores { get; set; }
}

//[AbpAuthorize(AppPermissions.Pages_Scheduling)]
public class AppointmentLocationService : ApplicationService, IAppointmentLocationService
{
    private readonly IRepository<County, int> _countyRepository;
    private readonly IRepository<Store, int> _storeRepository;
    private readonly ICountiesAppService _countiesAppService;
    private readonly IStoresAppService _storesAppService;

    public AppointmentLocationService(
        IRepository<County, int> countyRepository,
        IRepository<Store, int> storeRepository,
        ICountiesAppService countiesAppService,
        IStoresAppService storesAppService)
    {
        _countyRepository = countyRepository;
        _storeRepository = storeRepository;
        _countiesAppService = countiesAppService;
        _storesAppService = storesAppService;
    }

    public async Task<List<PostalCodeDto>> GetPostalCodesAsync()
    {
        // Get distinct postal codes from counties
        var postalCodes = await _countyRepository.GetAll()
            .Where(c => c.IsActive)
            .Select(c => new { c.PostalCode })
            .Distinct()
            .OrderBy(x => x.PostalCode)
            .ToListAsync();

        return postalCodes.Select((x, idx) => new PostalCodeDto
        {
            Id = idx, // Use index as ID since we don't have PostalCode entity
            Code = x.PostalCode,
            IsActive = true
        }).ToList();
    }

    public async Task<List<CountyDto>> GetCountiesForPostalCodeAsync(string postalCode)
    {
        var input = new GetCountiesByPostalCodeInput { PostalCode = postalCode };
        return await _countiesAppService.GetCountiesByPostalCodeAsync(input);
    }

    public async Task<List<StoreDto>> GetStoresForCountyAsync(int countyId)
    {
        var input = new GetStoresByCountyInput { CountyId = countyId };
        return await _storesAppService.GetStoresByCountyAsync(input);
    }

    public async Task<AppointmentLocationData> GetAppointmentLocationDataAsync(AppointmentLocationSelectorInput input)
    {
        var data = new AppointmentLocationData
        {
            AvailablePostalCodes = await GetPostalCodesAsync()
        };

        if (!string.IsNullOrWhiteSpace(input.PostalCode))
        {
            data.SelectedPostalCode = data.AvailablePostalCodes
                .FirstOrDefault(p => p.Code == input.PostalCode);

            if (data.SelectedPostalCode == null)
            {
                throw new UserFriendlyException("Selected postal code not found");
            }

            data.AvailableCounties = await GetCountiesForPostalCodeAsync(input.PostalCode);

            if (input.CountyId.HasValue)
            {
                data.SelectedCounty = data.AvailableCounties
                    .FirstOrDefault(c => c.Id == input.CountyId.Value);

                if (data.SelectedCounty == null)
                {
                    throw new UserFriendlyException("Selected county not found for the postal code");
                }

                data.AvailableStores = await GetStoresForCountyAsync(input.CountyId.Value);

                if (input.StoreId.HasValue)
                {
                    data.SelectedStore = data.AvailableStores
                        .FirstOrDefault(s => s.Id == input.StoreId.Value);

                    if (data.SelectedStore == null)
                    {
                        throw new UserFriendlyException("Selected store not found for the county");
                    }
                }
            }
        }

        return data;
    }
}
