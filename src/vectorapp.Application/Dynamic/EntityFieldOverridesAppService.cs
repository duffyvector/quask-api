using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Dynamic.Dtos;

namespace vectorapp.Dynamic;

[AbpAuthorize(AppPermissions.Pages_Administration_EntityFieldOverrides)]
public class EntityFieldOverridesAppService(
    IRepository<EntityFieldOverride, Guid> entityFieldOverrideRepository)
    : vectorappAppServiceBase, IEntityFieldOverridesAppService
{
    private readonly IRepository<EntityFieldOverride, Guid> _entityFieldOverrideRepository = entityFieldOverrideRepository;

    public virtual async Task<PagedResultDto<GetEntityFieldOverrideForViewDto>> GetAll(GetAllEntityFieldOverridesInput input)
    {
        var query = _entityFieldOverrideRepository.GetAll()
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter),
                e => e.EntityName.Contains(input.Filter) || e.FieldName.Contains(input.Filter))
            .WhereIf(!string.IsNullOrWhiteSpace(input.EntityNameFilter),
                e => e.EntityName.Contains(input.EntityNameFilter))
            .WhereIf(!string.IsNullOrWhiteSpace(input.FieldNameFilter),
                e => e.FieldName.Contains(input.FieldNameFilter))
            .WhereIf(input.IsSearchableOverrideFilter.HasValue && input.IsSearchableOverrideFilter > -1,
                e => e.IsSearchableOverride == (input.IsSearchableOverrideFilter == 1))
            .WhereIf(input.IsFilterableOverrideFilter.HasValue && input.IsFilterableOverrideFilter > -1,
                e => e.IsFilterableOverride == (input.IsFilterableOverrideFilter == 1))
            .WhereIf(input.IsSortableOverrideFilter.HasValue && input.IsSortableOverrideFilter > -1,
                e => e.IsSortableOverride == (input.IsSortableOverrideFilter == 1))
            .WhereIf(input.IsVisibleOverrideFilter.HasValue && input.IsVisibleOverrideFilter > -1,
                e => e.IsVisibleOverride == (input.IsVisibleOverrideFilter == 1))
            .WhereIf(input.IsSensitiveOverrideFilter.HasValue && input.IsSensitiveOverrideFilter > -1,
                e => e.IsSensitiveOverride == (input.IsSensitiveOverrideFilter == 1));

        var totalCount = await query.CountAsync();

        var page = query
            .OrderBy(input.Sorting ?? "entityName asc")
            .PageBy(input);

        var list = await page.ToListAsync();

        var items = new List<GetEntityFieldOverrideForViewDto>();
        foreach (var item in list)
        {
            items.Add(new GetEntityFieldOverrideForViewDto
            {
                EntityFieldOverride = ObjectMapper.Map<EntityFieldOverrideDto>(item)
            });
        }

        return new PagedResultDto<GetEntityFieldOverrideForViewDto>(totalCount, items);
    }

    [AbpAuthorize(AppPermissions.Pages_Administration_EntityFieldOverrides_Edit)]
    public virtual async Task<GetEntityFieldOverrideForEditOutput> GetEntityFieldOverrideForEdit(EntityDto<Guid> input)
    {
        var entity = await _entityFieldOverrideRepository.FirstOrDefaultAsync(input.Id);

        return new GetEntityFieldOverrideForEditOutput
        {
            EntityFieldOverride = ObjectMapper.Map<CreateOrEditEntityFieldOverrideDto>(entity)
        };
    }

    public virtual async Task CreateOrEdit(CreateOrEditEntityFieldOverrideDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_Administration_EntityFieldOverrides_Create)]
    protected virtual async Task Create(CreateOrEditEntityFieldOverrideDto input)
    {
        var exists = await _entityFieldOverrideRepository.GetAll().AnyAsync(x =>
            x.EntityName == input.EntityName && x.FieldName == input.FieldName);

        if (exists)
        {
            throw new Abp.UI.UserFriendlyException("An override for this entity and field already exists.");
        }

        var entity = ObjectMapper.Map<EntityFieldOverride>(input);

        if (AbpSession.TenantId.HasValue)
        {
            entity.TenantId = AbpSession.TenantId;
        }

        await _entityFieldOverrideRepository.InsertAsync(entity);
    }

    [AbpAuthorize(AppPermissions.Pages_Administration_EntityFieldOverrides_Edit)]
    protected virtual async Task Update(CreateOrEditEntityFieldOverrideDto input)
    {
        var entity = await _entityFieldOverrideRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, entity);
    }

    [AbpAuthorize(AppPermissions.Pages_Administration_EntityFieldOverrides_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _entityFieldOverrideRepository.DeleteAsync(input.Id);
    }
}
