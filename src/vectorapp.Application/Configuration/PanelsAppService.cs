using vectorapp.Configuration;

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

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Panels)]
public class PanelsAppService : vectorappAppServiceBase, IPanelsAppService
{
    private readonly IRepository<Panel, Guid> _panelRepository;
    private readonly IRepository<MyDashboard, Guid> _lookup_dashboardRepository;
    private readonly IRepository<PanelPrompt, Guid> _panelPromptRepository;
    private readonly IRepository<Prompt, Guid> _promptRepository;

    public PanelsAppService(
        IRepository<Panel, Guid> panelRepository,
        IRepository<MyDashboard, Guid> lookup_dashboardRepository,
        IRepository<PanelPrompt, Guid> panelPromptRepository,
        IRepository<Prompt, Guid> promptRepository)
    {
        _panelRepository = panelRepository;
        _lookup_dashboardRepository = lookup_dashboardRepository;
        _panelPromptRepository = panelPromptRepository;
        _promptRepository = promptRepository;

    }

    public virtual async Task<PagedResultDto<GetPanelForViewDto>> GetAll(GetAllPanelsInput input)
    {

        var filteredPanels = _panelRepository.GetAll()
                        .Include(e => e.DashboardFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Header.Contains(input.Filter) || e.Settings.Contains(input.Filter) || e.Footer.Contains(input.Filter) || e.Name.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.HeaderFilter), e => e.Header.Contains(input.HeaderFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FooterFilter), e => e.Footer.Contains(input.FooterFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(input.DashboardIdFilter != null, e => e.DashboardId == input.DashboardIdFilter);

        var pagedAndFilteredPanels = filteredPanels
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var panels = from o in pagedAndFilteredPanels
                     join o1 in _lookup_dashboardRepository.GetAll() on o.DashboardId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new
                     {

                         o.Header,
                         o.Footer,
                         o.Name,
                         o.Settings,
                         o.HtmlTemplate,
                         Id = o.Id,
                         DashboardTitle = s1 == null || s1.Title == null ? "" : s1.Title.ToString(),
                         o.DisplayType
                     };

        var totalCount = await filteredPanels.CountAsync();

        var dbList = await panels.ToListAsync();
        var results = new List<GetPanelForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetPanelForViewDto()
            {
                Panel = new PanelDto
                {

                    Header = o.Header,
                    Footer = o.Footer,
                    Name = o.Name,
                    Settings = o.Settings,
                    HtmlTemplate = o.HtmlTemplate,
                    DisplayType = o.DisplayType,
                    Id = o.Id,
                },
                DashboardTitle = o.DashboardTitle
            };

            results.Add(res);
        }

        return new PagedResultDto<GetPanelForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetPanelForViewDto> GetPanelForView(EntityDto<Guid> input)
    {
        var panel = await _panelRepository.GetAsync(input.Id);

        var output = new GetPanelForViewDto { Panel = ObjectMapper.Map<PanelDto>(panel) };

        if (output.Panel.DashboardId != null)
        {
            var _lookupDashboard = await _lookup_dashboardRepository.FirstOrDefaultAsync((Guid)output.Panel.DashboardId);
            output.DashboardTitle = _lookupDashboard?.Title.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_Panels_Edit)]
    public virtual async Task<GetPanelForEditOutput> GetPanelForEdit(EntityDto<Guid> input)
    {
        var panel = await _panelRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetPanelForEditOutput { Panel = ObjectMapper.Map<CreateOrEditPanelDto>(panel) };

        if (output.Panel.DashboardId != null)
        {
            var _lookupDashboard = await _lookup_dashboardRepository.FirstOrDefaultAsync((Guid)output.Panel.DashboardId);
            output.DashboardTitle = _lookupDashboard?.Title.ToString();
        }

        return output;
    }

    public virtual async Task<EntityDto<Guid>> CreateOrEdit(CreateOrEditPanelDto input)
    {
        if (input.Id == null)
        {
            return await Create(input);
        }
        else
        {
            return await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_Panels_Create)]
    protected virtual async Task<EntityDto<Guid>> Create(CreateOrEditPanelDto input)
    {
        var panel = ObjectMapper.Map<Panel>(input);

        if (AbpSession.TenantId != null)
        {
            panel.TenantId = (int?)AbpSession.TenantId;
        }

        await _panelRepository.InsertAsync(panel);

        return new EntityDto<Guid>(panel.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_Panels_Edit)]
    protected virtual async Task<EntityDto<Guid>> Update(CreateOrEditPanelDto input)
    {
        var panel = await _panelRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, panel);

        return new EntityDto<Guid>(panel.Id);
    }

    /// <summary>
    /// Clones the panel and creates new Prompt + PanelPrompt rows (copies command/user prompt text) so the copy can be edited independently.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Panels_Create)]
    public virtual async Task<EntityDto<Guid>> ClonePanel(EntityDto<Guid> input)
    {
        if (input.Id == default)
        {
            throw new UserFriendlyException("Panel id is required.");
        }

        var sourcePanel = await _panelRepository.FirstOrDefaultAsync(input.Id);
        if (sourcePanel == null)
        {
            throw new UserFriendlyException("Panel not found.");
        }

        var links = await _panelPromptRepository.GetAll()
            .Where(pp => pp.PanelId == input.Id && pp.PromptId != null)
            .ToListAsync();

        if (links.Count > 0)
        {
            await PermissionChecker.AuthorizeAsync(AppPermissions.Pages_Prompts_Create);
            await PermissionChecker.AuthorizeAsync(AppPermissions.Pages_PanelPrompts_Create);
        }

        var copySuffix = $" ({L("Copy")})";

        var panelDto = ObjectMapper.Map<CreateOrEditPanelDto>(sourcePanel);
        panelDto.Id = null;
        panelDto.Name = AppendCopySuffix(panelDto.Name, copySuffix, PanelConsts.MaxNameLength);

        var newPanel = ObjectMapper.Map<Panel>(panelDto);
        if (AbpSession.TenantId != null)
        {
            newPanel.TenantId = (int?)AbpSession.TenantId;
        }

        await _panelRepository.InsertAsync(newPanel);

        foreach (var link in links)
        {
            var sourcePrompt = await _promptRepository.FirstOrDefaultAsync(link.PromptId!.Value);
            if (sourcePrompt == null)
            {
                continue;
            }

            var newPrompt = new Prompt
            {
                TenantId = AbpSession.TenantId != null ? (int?)AbpSession.TenantId : sourcePrompt.TenantId,
                UserPrompt = (sourcePrompt.UserPrompt ?? string.Empty).TrimEnd() + copySuffix,
                Command = sourcePrompt.Command,
                ResultSet = sourcePrompt.ResultSet,
                DatasetId = sourcePrompt.DatasetId,
            };

            await _promptRepository.InsertAsync(newPrompt);

            var newLink = new PanelPrompt
            {
                TenantId = AbpSession.TenantId != null ? (int?)AbpSession.TenantId : sourcePrompt.TenantId,
                PanelId = newPanel.Id,
                PromptId = newPrompt.Id,
            };

            await _panelPromptRepository.InsertAsync(newLink);
        }

        return new EntityDto<Guid>(newPanel.Id);
    }

    private static string AppendCopySuffix(string name, string suffix, int maxLength)
    {
        var baseName = string.IsNullOrWhiteSpace(name) ? "Panel" : name.TrimEnd();
        var combined = baseName + suffix;
        if (combined.Length <= maxLength)
        {
            return combined;
        }

        return combined.Substring(0, maxLength);
    }

    [AbpAuthorize(AppPermissions.Pages_Panels_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _panelRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_Panels)]
    public async Task<PagedResultDto<PanelDashboardLookupTableDto>> GetAllDashboardForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_dashboardRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Title != null && e.Title.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var dashboardList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<PanelDashboardLookupTableDto>();
        foreach (var dashboard in dashboardList)
        {

            lookupTableDtoList.Add(new PanelDashboardLookupTableDto
            {
                Id = dashboard.Id,
                DisplayName = dashboard.Title.ToString()
            });
        }

        return new PagedResultDto<PanelDashboardLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<PanelDashboardLookupTableDto> GetDashboardForPanelLookup(EntityDto<Guid> input)
    {
        var dashboard = await _lookup_dashboardRepository.FirstOrDefaultAsync(input.Id);

        if (dashboard == null)
        {
            return null;
        }

        return new PanelDashboardLookupTableDto
        {
            Id = dashboard.Id,
            DisplayName = dashboard.Title
        };
    }

}