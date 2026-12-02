using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Scheduling.Dtos;

namespace vectorapp.Scheduling;

public interface IStoresAppService : IApplicationService
{
    Task<PagedResultDto<StoreDto>> GetAllAsync(GetAllStoresInput input);
    Task<StoreDto> GetAsync(EntityDto input);
    Task<StoreDto> CreateAsync(CreateOrEditStoreDto input);
    Task<StoreDto> UpdateAsync(CreateOrEditStoreDto input);
    Task DeleteAsync(EntityDto input);
    Task<List<StoreDto>> GetStoresByCountyAsync(GetStoresByCountyInput input);
}

[AbpAuthorize(AppPermissions.Pages_Scheduling_Stores)]
public class StoresAppService : ApplicationService, IStoresAppService
{
    private readonly IRepository<Store, int> _repository;
    private readonly IRepository<County, int> _countyRepository;

    public StoresAppService(
        IRepository<Store, int> repository,
        IRepository<County, int> countyRepository)
    {
        _repository = repository;
        _countyRepository = countyRepository;
    }

    public async Task<PagedResultDto<StoreDto>> GetAllAsync(GetAllStoresInput input)
    {
        var query = _repository.GetAll()
            .Include(s => s.CountyFk)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            query = query.Where(s => s.Name.Contains(input.Filter) || (s.Address != null && s.Address.Contains(input.Filter)));
        }

        if (!string.IsNullOrWhiteSpace(input.StoreNameFilter))
        {
            query = query.Where(s => s.Name.Contains(input.StoreNameFilter));
        }

        if (input.CountyIdFilter.HasValue)
        {
            query = query.Where(s => s.CountyId == input.CountyIdFilter.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(input.Sorting ?? "Id")
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToListAsync();

        var dtos = ObjectMapper.Map<List<StoreDto>>(items);

        return new PagedResultDto<StoreDto>(totalCount, dtos);
    }

    public async Task<StoreDto> GetAsync(EntityDto input)
    {
        var entity = await _repository.GetAll()
            .Include(s => s.CountyFk)
            .FirstOrDefaultAsync(s => s.Id == input.Id);
        if (entity == null)
            throw new UserFriendlyException("Store not found");
        return ObjectMapper.Map<StoreDto>(entity);
    }

    public async Task<StoreDto> CreateAsync(CreateOrEditStoreDto input)
    {
        var entity = ObjectMapper.Map<Store>(input);
        var created = await _repository.InsertAsync(entity);
        return ObjectMapper.Map<StoreDto>(created);
    }

    public async Task<StoreDto> UpdateAsync(CreateOrEditStoreDto input)
    {
        var entity = await _repository.GetAsync(input.Id);
        ObjectMapper.Map(input, entity);
        var updated = await _repository.UpdateAsync(entity);
        return ObjectMapper.Map<StoreDto>(updated);
    }

    public async Task DeleteAsync(EntityDto input)
    {
        await _repository.DeleteAsync(input.Id);
    }

    public async Task<List<StoreDto>> GetStoresByCountyAsync(GetStoresByCountyInput input)
    {
        // Verify county exists
        var county = await _countyRepository.FirstOrDefaultAsync(c => c.Id == input.CountyId);
        if (county == null)
        {
            throw new UserFriendlyException("County not found");
        }

        var items = await _repository.GetAll()
            .Where(s => s.CountyId == input.CountyId && s.IsActive)
            .Include(s => s.CountyFk)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return ObjectMapper.Map<List<StoreDto>>(items);
    }
}
