using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Application.Services.Dto;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using vectorapp.Configuration;
using vectorapp.Views.Dtos;

namespace vectorapp.Views;

[AbpAuthorize]
public class EntityViewAppService(
    IRepository<EntityView, Guid> entityViewRepository)
    : vectorappAppServiceBase, IEntityViewAppService
{
    private readonly IRepository<EntityView, Guid> _entityViewRepository = entityViewRepository;

    public async Task<List<EntityViewDto>> GetViewsForEntity(string entityName)
    {
        var userId = AbpSession.UserId;
        var tenantId = AbpSession.TenantId;

        var views = await _entityViewRepository
            .GetAll()
            .Where(v => v.EntityName == entityName
                && v.TenantId == tenantId
                && (v.IsPublic || v.UserId == userId))
            .OrderByDescending(v => v.IsDefault)
            .ThenBy(v => v.Name)
            .ToListAsync();

        return views.Select(MapToDto).ToList();
    }

    public async Task<EntityViewDto> SaveView(SaveEntityViewDto input)
    {
        EntityView view;

        if (input.Id.HasValue)
        {
            // Update — enforce ownership
            view = await _entityViewRepository.GetAsync(input.Id.Value);
            EnforceOwnership(view);

            view.Name = input.Name;
            view.IsPublic = input.IsPublic;
            view.ColumnsJson = input.ColumnsJson;
            view.FiltersJson = input.FiltersJson;
            view.Sorting = input.Sorting;

            // Handle IsDefault promotion
            if (input.IsDefault && !view.IsDefault)
                await ClearDefaultsForUserAndEntityAsync(input.EntityName, view.Id);

            view.IsDefault = input.IsDefault;
        }
        else
        {
            // Create
            view = new EntityView
            {
                Id = Guid.NewGuid(),
                EntityName = input.EntityName,
                Name = input.Name,
                IsPublic = input.IsPublic,
                IsDefault = input.IsDefault,
                ColumnsJson = input.ColumnsJson,
                FiltersJson = input.FiltersJson,
                Sorting = input.Sorting,
                UserId = AbpSession.UserId,
                TenantId = AbpSession.TenantId,
            };

            if (input.IsDefault)
                await ClearDefaultsForUserAndEntityAsync(input.EntityName, null);

            await _entityViewRepository.InsertAsync(view);
        }

        return MapToDto(view);
    }

    public async Task DeleteView(EntityDto<Guid> input)
    {
        var view = await _entityViewRepository.GetAsync(input.Id);
        EnforceOwnership(view);
        await _entityViewRepository.DeleteAsync(view);
    }

    public async Task SetDefaultView(EntityDto<Guid> input)
    {
        var view = await _entityViewRepository.GetAsync(input.Id);

        // Any user can set a public view as their default, but only owner can set private
        if (!view.IsPublic)
            EnforceOwnership(view);

        await ClearDefaultsForUserAndEntityAsync(view.EntityName, view.Id);
        view.IsDefault = true;
    }

    // Clears IsDefault on all views for the current user + entity, except the one being set
    private async Task ClearDefaultsForUserAndEntityAsync(string entityName, Guid? exceptId)
    {
        var userId = AbpSession.UserId;
        var existing = await _entityViewRepository
            .GetAll()
            .Where(v => v.EntityName == entityName
                && v.UserId == userId
                && v.IsDefault
                && (!exceptId.HasValue || v.Id != exceptId.Value))
            .ToListAsync();

        foreach (var v in existing)
            v.IsDefault = false;
    }

    private void EnforceOwnership(EntityView view)
    {
        if (view.UserId != AbpSession.UserId)
            throw new UserFriendlyException("You can only modify your own views.");
    }

    private static EntityViewDto MapToDto(EntityView v) => new EntityViewDto
    {
        Id = v.Id,
        EntityName = v.EntityName,
        Name = v.Name,
        IsDefault = v.IsDefault,
        IsPublic = v.IsPublic,
        ColumnsJson = v.ColumnsJson,
        FiltersJson = v.FiltersJson,
        Sorting = v.Sorting,
        UserId = v.UserId,
        CreatorUserId = v.CreatorUserId,
    };
}
