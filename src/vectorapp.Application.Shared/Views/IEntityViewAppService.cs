using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Views.Dtos;

namespace vectorapp.Views;

public interface IEntityViewAppService : IApplicationService
{
    /// <summary>
    /// Returns all views available to the current user for the given entity:
    /// public views (from any user in the tenant) plus the current user's own private views.
    /// Ordered by IsDefault descending, then Name ascending.
    /// </summary>
    Task<List<EntityViewDto>> GetViewsForEntity(string entityName);

    /// <summary>
    /// Creates or updates a saved view.
    /// On create, ownership is set to the current user automatically.
    /// On update, only the view owner may modify it.
    /// If IsDefault is true, any other default view for the same user+entity is cleared.
    /// </summary>
    Task<EntityViewDto> SaveView(SaveEntityViewDto input);

    /// <summary>
    /// Deletes a saved view. Only the view owner may delete their own views.
    /// </summary>
    Task DeleteView(EntityDto<Guid> input);

    /// <summary>
    /// Sets the given view as the current user's default for its entity.
    /// Clears IsDefault on any other view the user has for the same entity.
    /// </summary>
    Task SetDefaultView(EntityDto<Guid> input);
}
