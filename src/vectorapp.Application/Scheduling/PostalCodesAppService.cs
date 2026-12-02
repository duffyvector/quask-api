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

public interface IPostalCodesAppService : IApplicationService
{
    Task<PagedResultDto<PostalCodeDto>> GetAllAsync(GetAllPostalCodesInput input);
    Task<PostalCodeDto> GetAsync(EntityDto input);
    Task<PostalCodeDto> CreateAsync(CreateOrEditPostalCodeDto input);
    Task<PostalCodeDto> UpdateAsync(CreateOrEditPostalCodeDto input);
    Task DeleteAsync(EntityDto input);
    Task<List<PostalCodeDto>> GetAllActiveAsync();
}

[AbpAuthorize(AppPermissions.Pages_Scheduling_PostalCodes)]
public class PostalCodesAppService : ApplicationService, IPostalCodesAppService
{
    private readonly IRepository<PostalCode, int> _repository;

    public PostalCodesAppService(IRepository<PostalCode, int> repository)
    {
        _repository = repository;
    }

    public async Task<PagedResultDto<PostalCodeDto>> GetAllAsync(GetAllPostalCodesInput input)
    {
        var query = _repository.GetAll().AsQueryable();

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            query = query.Where(p => p.Code.Contains(input.Filter) || (p.Description != null && p.Description.Contains(input.Filter)));
        }

        if (!string.IsNullOrWhiteSpace(input.PostalCodeFilter))
        {
            query = query.Where(p => p.Code.Contains(input.PostalCodeFilter));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(input.Sorting ?? "Id")
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToListAsync();

        var dtos = ObjectMapper.Map<List<PostalCodeDto>>(items);

        return new PagedResultDto<PostalCodeDto>(totalCount, dtos);
    }

    public async Task<PostalCodeDto> GetAsync(EntityDto input)
    {
        var entity = await _repository.GetAsync(input.Id);
        return ObjectMapper.Map<PostalCodeDto>(entity);
    }

    public async Task<PostalCodeDto> CreateAsync(CreateOrEditPostalCodeDto input)
    {
        var entity = ObjectMapper.Map<PostalCode>(input);
        var created = await _repository.InsertAsync(entity);
        return ObjectMapper.Map<PostalCodeDto>(created);
    }

    public async Task<PostalCodeDto> UpdateAsync(CreateOrEditPostalCodeDto input)
    {
        var entity = await _repository.GetAsync(input.Id);
        ObjectMapper.Map(input, entity);
        var updated = await _repository.UpdateAsync(entity);
        return ObjectMapper.Map<PostalCodeDto>(updated);
    }

    public async Task DeleteAsync(EntityDto input)
    {
        await _repository.DeleteAsync(input.Id);
    }

    public async Task<List<PostalCodeDto>> GetAllActiveAsync()
    {
        var items = await _repository.GetAll()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Code)
            .ToListAsync();

        return ObjectMapper.Map<List<PostalCodeDto>>(items);
    }
}
