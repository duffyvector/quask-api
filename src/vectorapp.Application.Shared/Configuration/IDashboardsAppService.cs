using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IDashboardsAppService : IApplicationService
{
    Task<PagedResultDto<GetDashboardForViewDto>> GetAll(GetAllDashboardsInput input);

    Task<GetDashboardForViewDto> GetDashboardForView(EntityDto<Guid> input);

    Task<GetDashboardForEditOutput> GetDashboardForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditDashboardDto input);

    Task Delete(EntityDto<Guid> input);

    /// <summary>
    /// Adds a role to a dashboard, granting that role access to the dashboard.
    /// </summary>
    Task AddRoleToDashboard(AddRoleToDashboardInput input);

    /// <summary>
    /// Removes a role from a dashboard, revoking that role's access.
    /// </summary>
    Task RemoveRoleFromDashboard(RemoveRoleFromDashboardInput input);

    /// <summary>
    /// Gets all roles assigned to a specific dashboard.
    /// </summary>
    Task<List<DashboardRoleDto>> GetDashboardRoles(GetDashboardRolesInput input);

    /// <summary>
    /// Gets all available roles for assignment to dashboards.
    /// </summary>
    Task<List<DashboardRoleDto>> GetAvailableRolesForDashboard(Guid dashboardId);
}