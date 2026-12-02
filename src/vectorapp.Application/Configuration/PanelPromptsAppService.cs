using System;
using System.Data;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.EntityFrameworkCore.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace vectorapp.Configuration;

public class PanelPromptDataResultDto
{
    public Guid PanelPromptId { get; set; }
    public Guid? PromptId { get; set; }
    public string PromptUserPrompt { get; set; }
    public string PromptCommand { get; set; }
    public List<Dictionary<string, object>> Data { get; set; }
}

[AbpAuthorize(AppPermissions.Pages_PanelPrompts)]
public class PanelPromptsAppService : vectorappAppServiceBase, IPanelPromptsAppService
{
    private readonly IRepository<PanelPrompt, Guid> _panelPromptRepository;
    private readonly IRepository<Prompt, Guid> _lookup_promptRepository;
    private readonly IRepository<Panel, Guid> _lookup_panelRepository;
    private readonly IRepository<MyDashboard, Guid> _dashboardRepository;

    public PanelPromptsAppService(
        IRepository<PanelPrompt, Guid> panelPromptRepository,
        IRepository<Prompt, Guid> lookup_promptRepository,
        IRepository<Panel, Guid> lookup_panelRepository,
        IRepository<MyDashboard, Guid> dashboardRepository)
    {
        _panelPromptRepository = panelPromptRepository;
        _lookup_promptRepository = lookup_promptRepository;
        _lookup_panelRepository = lookup_panelRepository;
        _dashboardRepository = dashboardRepository;
    }

    public virtual async Task<PagedResultDto<GetPanelPromptForViewDto>> GetAll(GetAllPanelPromptsInput input)
    {

        var filteredPanelPrompts = _panelPromptRepository.GetAll()
                        .Include(e => e.PromptFk)
                        .Include(e => e.PanelFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false)
                    .WhereIf(input.PanelIdFilter != null, e => e.PanelId == input.PanelIdFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PromptUserPromptFilter), e => e.PromptFk != null && e.PromptFk.UserPrompt == input.PromptUserPromptFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PanelHeaderFilter), e => e.PanelFk != null && e.PanelFk.Header == input.PanelHeaderFilter);

        var pagedAndFilteredPanelPrompts = filteredPanelPrompts
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var panelPrompts = from o in pagedAndFilteredPanelPrompts
                           join o1 in _lookup_promptRepository.GetAll() on o.PromptId equals o1.Id into j1
                           from s1 in j1.DefaultIfEmpty()

                           join o2 in _lookup_panelRepository.GetAll() on o.PanelId equals o2.Id into j2
                           from s2 in j2.DefaultIfEmpty()

                           select new
                           {

                               Id = o.Id,
                               PromptUserPrompt = s1 == null || s1.UserPrompt == null ? "" : s1.UserPrompt.ToString(),
                               PromptCommand = s1 == null || s1.Command == null ? "" : s1.Command.ToString(),
                               PanelHeader = s2 == null || s2.Header == null ? "" : s2.Header.ToString()
                           };

        var totalCount = await filteredPanelPrompts.CountAsync();

        var dbList = await panelPrompts.ToListAsync();
        var results = new List<GetPanelPromptForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetPanelPromptForViewDto()
            {
                PanelPrompt = new PanelPromptDto
                {

                    Id = o.Id,
                },
                PromptCommand = o.PromptCommand,
                PromptUserPrompt = o.PromptUserPrompt,
                PanelHeader = o.PanelHeader
            };

            results.Add(res);
        }

        return new PagedResultDto<GetPanelPromptForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetPanelPromptForViewDto> GetPanelPromptForView(EntityDto<Guid> input)
    {
        var panelPrompt = await _panelPromptRepository.GetAsync(input.Id);

        var output = new GetPanelPromptForViewDto { PanelPrompt = ObjectMapper.Map<PanelPromptDto>(panelPrompt) };

        if (output.PanelPrompt.PromptId != null)
        {
            var _lookupPrompt = await _lookup_promptRepository.FirstOrDefaultAsync((Guid)output.PanelPrompt.PromptId);
            output.PromptUserPrompt = _lookupPrompt?.UserPrompt.ToString();
        }

        if (output.PanelPrompt.PanelId != null)
        {
            var _lookupPanel = await _lookup_panelRepository.FirstOrDefaultAsync((Guid)output.PanelPrompt.PanelId);
            output.PanelHeader = _lookupPanel?.Header.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_PanelPrompts_Edit)]
    public virtual async Task<GetPanelPromptForEditOutput> GetPanelPromptForEdit(EntityDto<Guid> input)
    {
        var panelPrompt = await _panelPromptRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetPanelPromptForEditOutput { PanelPrompt = ObjectMapper.Map<CreateOrEditPanelPromptDto>(panelPrompt) };

        if (output.PanelPrompt.PromptId != null)
        {
            var _lookupPrompt = await _lookup_promptRepository.FirstOrDefaultAsync((Guid)output.PanelPrompt.PromptId);
            output.PromptUserPrompt = _lookupPrompt?.UserPrompt.ToString();
        }

        if (output.PanelPrompt.PanelId != null)
        {
            var _lookupPanel = await _lookup_panelRepository.FirstOrDefaultAsync((Guid)output.PanelPrompt.PanelId);
            output.PanelHeader = _lookupPanel?.Header.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditPanelPromptDto input)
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

    [AbpAuthorize(AppPermissions.Pages_PanelPrompts_Create)]
    protected virtual async Task Create(CreateOrEditPanelPromptDto input)
    {
        var panelPrompt = ObjectMapper.Map<PanelPrompt>(input);

        if (AbpSession.TenantId != null)
        {
            panelPrompt.TenantId = (int?)AbpSession.TenantId;
        }

        await _panelPromptRepository.InsertAsync(panelPrompt);

    }

    [AbpAuthorize(AppPermissions.Pages_PanelPrompts_Edit)]
    protected virtual async Task Update(CreateOrEditPanelPromptDto input)
    {
        var panelPrompt = await _panelPromptRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, panelPrompt);

    }

    [AbpAuthorize(AppPermissions.Pages_PanelPrompts_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _panelPromptRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_PanelPrompts)]
    public async Task<PagedResultDto<PanelPromptPromptLookupTableDto>> GetAllPromptForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_promptRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.UserPrompt != null && e.UserPrompt.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var promptList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<PanelPromptPromptLookupTableDto>();
        foreach (var prompt in promptList)
        {
            lookupTableDtoList.Add(new PanelPromptPromptLookupTableDto
            {
                Id = prompt.Id.ToString(),
                DisplayName = prompt.UserPrompt.ToString()
            });
        }

        return new PagedResultDto<PanelPromptPromptLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_PanelPrompts)]
    public async Task<PagedResultDto<PanelPromptPanelLookupTableDto>> GetAllPanelForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_panelRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Header != null && e.Header.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var panelList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<PanelPromptPanelLookupTableDto>();
        foreach (var panel in panelList)
        {
            lookupTableDtoList.Add(new PanelPromptPanelLookupTableDto
            {
                Id = panel.Id.ToString(),
                DisplayName = panel.Header.ToString()
            });
        }

        return new PagedResultDto<PanelPromptPanelLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<PanelPromptDataResultDto>> GetPanelDataAsync(GetPanelPrompDataInputDto input)
    {
        MyDashboard dashboardForDynamicParams = null;
        if (input.PanelId.HasValue)
        {
            var panelEntity = await _lookup_panelRepository.FirstOrDefaultAsync(input.PanelId.Value);
            if (panelEntity?.DashboardId != null)
            {
                dashboardForDynamicParams = await _dashboardRepository.FirstOrDefaultAsync(panelEntity.DashboardId.Value);
            }
        }

        var panelPrompts = await _panelPromptRepository.GetAll()
            .Where(x => x.PanelId == input.PanelId)
            .ToListAsync();

        var results = new List<PanelPromptDataResultDto>();

        foreach (var panelPrompt in panelPrompts)
        {
            var prompt = panelPrompt.PromptId.HasValue
                ? await _lookup_promptRepository.FirstOrDefaultAsync(panelPrompt.PromptId.Value)
                : null;

            var data = new List<Dictionary<string, object>>();

            if (prompt != null && !string.IsNullOrWhiteSpace(prompt.Command) &&
                (prompt.Command.TrimStart().StartsWith("select", StringComparison.OrdinalIgnoreCase) ||
                 prompt.Command.TrimStart().StartsWith("with ", StringComparison.OrdinalIgnoreCase)))
            {
                var dbContext = _panelPromptRepository.GetDbContext();
                var conn = dbContext.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open)
                    await conn.OpenAsync();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = prompt.Command;

                // Add parameters only if referenced in the SQL
                if (cmd.CommandText.Contains("@Month", StringComparison.OrdinalIgnoreCase) && input.Month.HasValue)
                {
                    var monthParam = cmd.CreateParameter();
                    monthParam.ParameterName = "@Month";
                    monthParam.DbType = System.Data.DbType.Int32;
                    monthParam.Value = input.Month.Value;
                    cmd.Parameters.Add(monthParam);
                }
                if (cmd.CommandText.Contains("@Year", StringComparison.OrdinalIgnoreCase) && input.Year.HasValue)
                {
                    var yearParam = cmd.CreateParameter();
                    yearParam.ParameterName = "@Year";
                    yearParam.DbType = System.Data.DbType.Int32;
                    yearParam.Value = input.Year.Value;
                    cmd.Parameters.Add(yearParam);
                }
                if (cmd.CommandText.Contains("@DataDate", StringComparison.OrdinalIgnoreCase) && input.DataDate.HasValue)
                {
                    var dataDateParam = cmd.CreateParameter();
                    dataDateParam.ParameterName = "@DataDate";
                    dataDateParam.DbType = System.Data.DbType.DateTime;
                    dataDateParam.Value = input.DataDate.Value;
                    cmd.Parameters.Add(dataDateParam);
                }
                if (cmd.CommandText.Contains("@StartDate", StringComparison.OrdinalIgnoreCase) && input.StartDate.HasValue)
                {
                    var startDateParam = cmd.CreateParameter();
                    startDateParam.ParameterName = "@StartDate";
                    startDateParam.DbType = System.Data.DbType.DateTime;
                    startDateParam.Value = input.StartDate.Value;
                    cmd.Parameters.Add(startDateParam);
                }
                if (cmd.CommandText.Contains("@EndDate", StringComparison.OrdinalIgnoreCase) && input.EndDate.HasValue)
                {
                    var endDateParam = cmd.CreateParameter();
                    endDateParam.ParameterName = "@EndDate";
                    endDateParam.DbType = System.Data.DbType.DateTime;
                    endDateParam.Value = input.EndDate.Value;
                    cmd.Parameters.Add(endDateParam);
                }

                AddDynamicDashboardParameters(cmd, input, dashboardForDynamicParams);

                var dbTransaction = dbContext.Database.CurrentTransaction;
                if (dbTransaction != null)
                {
                    cmd.Transaction = dbTransaction.GetDbTransaction();
                }

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        row[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? null : reader.GetValue(i);
                    }
                    data.Add(row);
                }
            }

            results.Add(new PanelPromptDataResultDto
            {
                PanelPromptId = panelPrompt.Id,
                PromptId = prompt?.Id,
                PromptUserPrompt = prompt?.UserPrompt,
                PromptCommand = prompt?.Command,
                Data = data
            });
        }

        return results;
    }

    private static void AddDynamicDashboardParameters(
        System.Data.Common.DbCommand cmd,
        GetPanelPrompDataInputDto input,
        MyDashboard dashboard)
    {
        if (string.IsNullOrWhiteSpace(input.DynamicParameterValues))
        {
            return;
        }

        Dictionary<string, string> values;
        try
        {
            values = JsonSerializer.Deserialize<Dictionary<string, string>>(input.DynamicParameterValues);
        }
        catch
        {
            return;
        }

        if (values == null || values.Count == 0)
        {
            return;
        }

        List<DashboardDynamicParameterDefinitionDto> definitions = null;
        if (dashboard != null && !string.IsNullOrWhiteSpace(dashboard.DynamicParameter))
        {
            try
            {
                definitions = JsonSerializer.Deserialize<List<DashboardDynamicParameterDefinitionDto>>(
                    dashboard.DynamicParameter,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                definitions = null;
            }
        }

        foreach (var kv in values)
        {
            var paramKey = kv.Key?.Trim();
            if (string.IsNullOrEmpty(paramKey) || string.IsNullOrEmpty(kv.Value))
            {
                continue;
            }

            var token = "@" + paramKey;
            if (!cmd.CommandText.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var def = definitions?.FirstOrDefault(d =>
                string.Equals(d?.SqlParameter?.Trim(), paramKey, StringComparison.OrdinalIgnoreCase));

            var typeNorm = def?.Type?.Trim() ?? string.Empty;
            var isDate = string.Equals(typeNorm, "date", StringComparison.OrdinalIgnoreCase);
            var isNumber = string.Equals(typeNorm, "number", StringComparison.OrdinalIgnoreCase);

            var p = cmd.CreateParameter();
            p.ParameterName = token;

            if (isDate && DateTime.TryParse(kv.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            {
                p.DbType = DbType.DateTime;
                p.Value = dt;
            }
            else if (isNumber)
            {
                if (!decimal.TryParse(
                        kv.Value,
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out var dec))
                {
                    continue;
                }

                p.DbType = DbType.Decimal;
                p.Value = dec;
            }
            else
            {
                p.DbType = DbType.String;
                p.Value = kv.Value;
            }

            cmd.Parameters.Add(p);
        }
    }

}
