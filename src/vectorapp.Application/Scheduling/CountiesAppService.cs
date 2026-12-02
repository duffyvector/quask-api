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

public interface ICountiesAppService : IApplicationService
{
    Task<PagedResultDto<CountyDto>> GetAllAsync(GetAllCountiesInput input);
    Task<CountyDto> GetAsync(EntityDto input);
    Task<CountyDto> CreateAsync(CreateOrEditCountyDto input);
    Task<CountyDto> UpdateAsync(CreateOrEditCountyDto input);
    Task DeleteAsync(EntityDto input);
    Task<List<CountyDto>> GetCountiesByPostalCodeAsync(GetCountiesByPostalCodeInput input);
}

[AbpAuthorize(AppPermissions.Pages_Scheduling_Counties)]
public class CountiesAppService : ApplicationService, ICountiesAppService
{
    private readonly IRepository<County, int> _repository;

    public CountiesAppService(
        IRepository<County, int> repository)
    {
        _repository = repository;
    }

    public async Task<PagedResultDto<CountyDto>> GetAllAsync(GetAllCountiesInput input)
    {
        var query = _repository.GetAll().AsQueryable();

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            query = query.Where(c => c.Name.Contains(input.Filter) || (c.Description != null && c.Description.Contains(input.Filter)));
        }

        if (!string.IsNullOrWhiteSpace(input.CountyNameFilter))
        {
            query = query.Where(c => c.Name.Contains(input.CountyNameFilter));
        }

        if (!string.IsNullOrWhiteSpace(input.PostalCodeFilter))
        {
            query = query.Where(c => c.PostalCode == input.PostalCodeFilter);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(input.Sorting ?? "Id")
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToListAsync();

        var dtos = ObjectMapper.Map<List<CountyDto>>(items);

        return new PagedResultDto<CountyDto>(totalCount, dtos);
    }

    public async Task<CountyDto> GetAsync(EntityDto input)
    {
        var entity = await _repository.GetAsync(input.Id);
        if (entity == null)
            throw new UserFriendlyException("County not found");
        return ObjectMapper.Map<CountyDto>(entity);
    }

    public async Task<CountyDto> CreateAsync(CreateOrEditCountyDto input)
    {
        var entity = ObjectMapper.Map<County>(input);
        var created = await _repository.InsertAsync(entity);
        return ObjectMapper.Map<CountyDto>(created);
    }

    public async Task<CountyDto> UpdateAsync(CreateOrEditCountyDto input)
    {
        var entity = await _repository.GetAsync(input.Id);
        ObjectMapper.Map(input, entity);
        var updated = await _repository.UpdateAsync(entity);
        return ObjectMapper.Map<CountyDto>(updated);
    }

    public async Task DeleteAsync(EntityDto input)
    {
        await _repository.DeleteAsync(input.Id);
    }

    public async Task<List<CountyDto>> GetCountiesByPostalCodeAsync(GetCountiesByPostalCodeInput input)
    {
        var items = await _repository.GetAll()
            .Where(c => c.PostalCode == input.PostalCode && c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return ObjectMapper.Map<List<CountyDto>>(items);
    }
}
