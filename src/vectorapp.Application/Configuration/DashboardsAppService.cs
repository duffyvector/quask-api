using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using vectorapp.Authorization.Roles;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Dashboards)]
public class DashboardsAppService : vectorappAppServiceBase, IDashboardsAppService
{
    private readonly IRepository<MyDashboard, Guid> _dashboardRepository;
    private readonly IRepository<DashboardRole, Guid> _dashboardRoleRepository;
    private readonly RoleManager _roleManager;

    public DashboardsAppService(
        IRepository<MyDashboard, Guid> dashboardRepository,
        IRepository<DashboardRole, Guid> dashboardRoleRepository,
        RoleManager roleManager)
    {
        _dashboardRepository = dashboardRepository;
        _dashboardRoleRepository = dashboardRoleRepository;
        _roleManager = roleManager;
    }

    public virtual async Task<PagedResultDto<GetDashboardForViewDto>> GetAll(GetAllDashboardsInput input)
    {

        var filteredDashboards = _dashboardRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Title.Contains(input.Filter) || e.Subheading.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TitleFilter), e => e.Title.Contains(input.TitleFilter));

        var pagedAndFilteredDashboards = filteredDashboards
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var dashboards = from o in pagedAndFilteredDashboards
                         select new
                         {

                             o.Title,
                             o.Subheading,
                             o.DateSelector,
                             o.DynamicParameter,
                             Id = o.Id
                         };

        var totalCount = await filteredDashboards.CountAsync();

        var dbList = await dashboards.ToListAsync();
        var results = new List<GetDashboardForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetDashboardForViewDto()
            {
                Dashboard = new DashboardDto
                {

                    Title = o.Title,
                    Subheading = o.Subheading,
                    DateSelector = (Dtos.DateSelectorType)o.DateSelector,
                    DynamicParameter = o.DynamicParameter,
                    Id = o.Id,
                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetDashboardForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetDashboardForViewDto> GetDashboardForView(EntityDto<Guid> input)
    {
        var dashboard = await _dashboardRepository.GetAsync(input.Id);

        var output = new GetDashboardForViewDto { Dashboard = ObjectMapper.Map<DashboardDto>(dashboard) };

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_Dashboards_Edit)]
    public virtual async Task<GetDashboardForEditOutput> GetDashboardForEdit(EntityDto<Guid> input)
    {
        var dashboard = await _dashboardRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetDashboardForEditOutput { Dashboard = ObjectMapper.Map<CreateOrEditDashboardDto>(dashboard) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditDashboardDto input)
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

    [AbpAuthorize(AppPermissions.Pages_Dashboards_Create)]
    protected virtual async Task Create(CreateOrEditDashboardDto input)
    {
        var dashboard = ObjectMapper.Map<MyDashboard>(input);

        if (AbpSession.TenantId != null)
        {
            dashboard.TenantId = (int?)AbpSession.TenantId;
        }

        await _dashboardRepository.InsertAsync(dashboard);

    }

    [AbpAuthorize(AppPermissions.Pages_Dashboards_Edit)]
    protected virtual async Task Update(CreateOrEditDashboardDto input)
    {
        var dashboard = await _dashboardRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, dashboard);

    }

    [AbpAuthorize(AppPermissions.Pages_Dashboards_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _dashboardRepository.DeleteAsync(input.Id);
    }

    #region Dashboard Role Management

    /// <summary>
    /// Adds a role to a dashboard, granting that role access to the dashboard.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Dashboards_Edit)]
    public virtual async Task AddRoleToDashboard(AddRoleToDashboardInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        // Validate dashboard exists and user has access
        var dashboard = await _dashboardRepository.FirstOrDefaultAsync(input.DashboardId);
        if (dashboard == null)
        {
            throw new UserFriendlyException("Dashboard not found.");
        }

        if (dashboard.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dashboard.");
        }

        // Check if role assignment already exists
        var existingAssignment = await _dashboardRoleRepository.FirstOrDefaultAsync(dr =>
            dr.DashboardId == input.DashboardId && dr.RoleId == input.RoleId);

        if (existingAssignment != null)
        {
            throw new UserFriendlyException("This role is already assigned to the dashboard.");
        }

        // Create new role assignment
        var dashboardRole = new DashboardRole
        {
            DashboardId = input.DashboardId,
            RoleId = input.RoleId,
            TenantId = AbpSession.TenantId
        };

        await _dashboardRoleRepository.InsertAsync(dashboardRole);

        Logger.Info($"Role {input.RoleId} added to dashboard {input.DashboardId}");
    }

    /// <summary>
    /// Removes a role from a dashboard, revoking that role's access.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Dashboards_Edit)]
    public virtual async Task RemoveRoleFromDashboard(RemoveRoleFromDashboardInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        // Validate dashboard exists and user has access
        var dashboard = await _dashboardRepository.FirstOrDefaultAsync(input.DashboardId);
        if (dashboard == null)
        {
            throw new UserFriendlyException("Dashboard not found.");
        }

        if (dashboard.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dashboard.");
        }

        // Find and remove the role assignment
        var dashboardRole = await _dashboardRoleRepository.FirstOrDefaultAsync(dr =>
            dr.DashboardId == input.DashboardId && dr.RoleId == input.RoleId);

        if (dashboardRole == null)
        {
            throw new UserFriendlyException("Role assignment not found.");
        }

        await _dashboardRoleRepository.DeleteAsync(dashboardRole);

        Logger.Info($"Role {input.RoleId} removed from dashboard {input.DashboardId}");
    }

    /// <summary>
    /// Gets all roles assigned to a specific dashboard.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Dashboards)]
    public virtual async Task<List<DashboardRoleDto>> GetDashboardRoles(GetDashboardRolesInput input)
    {
        if (input == null || input.DashboardId == Guid.Empty)
        {
            throw new UserFriendlyException("Dashboard ID is required.");
        }

        // Validate dashboard exists and user has access
        var dashboard = await _dashboardRepository.FirstOrDefaultAsync(input.DashboardId);
        if (dashboard == null)
        {
            throw new UserFriendlyException("Dashboard not found.");
        }

        if (dashboard.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dashboard.");
        }

        // Get all role assignments for this dashboard
        var query = from dr in _dashboardRoleRepository.GetAll()
                    join r in _roleManager.Roles on dr.RoleId equals r.Id
                    where dr.DashboardId == input.DashboardId
                    select new DashboardRoleDto
                    {
                        Id = dr.Id,
                        DashboardId = dr.DashboardId,
                        RoleId = dr.RoleId,
                        RoleName = r.Name,
                        RoleDisplayName = r.DisplayName,
                        CreationTime = dr.CreationTime
                    };

        return await query.ToListAsync();
    }

    /// <summary>
    /// Gets all available roles that can be assigned to dashboards.
    /// Returns roles not yet assigned to the specified dashboard.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Dashboards_Edit)]
    public virtual async Task<List<DashboardRoleDto>> GetAvailableRolesForDashboard(Guid dashboardId)
    {
        if (dashboardId == Guid.Empty)
        {
            throw new UserFriendlyException("Dashboard ID is required.");
        }

        // Validate dashboard exists and user has access
        var dashboard = await _dashboardRepository.FirstOrDefaultAsync(dashboardId);
        if (dashboard == null)
        {
            throw new UserFriendlyException("Dashboard not found.");
        }

        if (dashboard.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dashboard.");
        }

        // Get roles already assigned to this dashboard
        var assignedRoleIds = await _dashboardRoleRepository.GetAll()
            .Where(dr => dr.DashboardId == dashboardId)
            .Select(dr => dr.RoleId)
            .ToListAsync();

        // Get all roles not yet assigned
        var availableRoles = await _roleManager.Roles
            .Where(r => !assignedRoleIds.Contains(r.Id))
            .Where(r => r.TenantId == AbpSession.TenantId || (!AbpSession.TenantId.HasValue && r.TenantId == null))
            .Select(r => new DashboardRoleDto
            {
                RoleId = r.Id,
                RoleName = r.Name,
                RoleDisplayName = r.DisplayName
            })
            .ToListAsync();

        return availableRoles;
    }

    #endregion
}
