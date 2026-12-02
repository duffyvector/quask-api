using vectorapp.Configuration;

using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Exporting;
using vectorapp.Exporting;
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

[AbpAuthorize(AppPermissions.Pages_ExportJobExecutions)]
public class ExportJobExecutionsAppService(

                IRepository<ExportJobExecution, Guid> exportJobExecutionRepository

                    , IExportJobExecutionsExcelExporter exportJobExecutionsExcelExporter

                        , IRepository<ExportJob, Guid> lookupExportJobRepository

                )
             : vectorappAppServiceBase, IExportJobExecutionsAppService
{

    private readonly IRepository<ExportJobExecution, Guid> _exportJobExecutionRepository = exportJobExecutionRepository;

    private readonly IExportJobExecutionsExcelExporter _exportJobExecutionsExcelExporter = exportJobExecutionsExcelExporter;

    private readonly IRepository<ExportJob, Guid> _lookupExportJobRepository = lookupExportJobRepository;

    public virtual async Task<PagedResultDto<GetExportJobExecutionForViewDto>> GetAll(GetAllExportJobExecutionsInput input)
    {

        var filteredExportJobExecutions = _exportJobExecutionRepository.GetAll()
                    .WhereIf(input.ExportJobIdFilter.HasValue, e => e.ExportJobId == input.ExportJobIdFilter.Value)
                        .Include(e => e.ExportJobFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Status.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.LogDetails.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter), e => e.Status.Contains(input.StatusFilter))
                        .WhereIf(input.MinExecutedAtFilter != null, e => e.ExecutedAt >= input.MinExecutedAtFilter)
                        .WhereIf(input.MaxExecutedAtFilter != null, e => e.ExecutedAt <= input.MaxExecutedAtFilter)
                        .WhereIf(input.MinCompletedAtFilter != null, e => e.CompletedAt >= input.MinCompletedAtFilter)
                        .WhereIf(input.MaxCompletedAtFilter != null, e => e.CompletedAt <= input.MaxCompletedAtFilter)
                        .WhereIf(input.MinDurationMillisectondsFilter != null, e => e.DurationMillisectonds >= input.MinDurationMillisectondsFilter)
                        .WhereIf(input.MaxDurationMillisectondsFilter != null, e => e.DurationMillisectonds <= input.MaxDurationMillisectondsFilter)
                        .WhereIf(input.MinRowsProcessedFilter != null, e => e.RowsProcessed >= input.MinRowsProcessedFilter)
                        .WhereIf(input.MaxRowsProcessedFilter != null, e => e.RowsProcessed <= input.MaxRowsProcessedFilter)
                        .WhereIf(input.MinRowsExportedFilter != null, e => e.RowsExported >= input.MinRowsExportedFilter)
                        .WhereIf(input.MaxRowsExportedFilter != null, e => e.RowsExported <= input.MaxRowsExportedFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.LogDetailsFilter), e => e.LogDetails.Contains(input.LogDetailsFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ExportJobNameFilter), e => e.ExportJobFk != null && e.ExportJobFk.Name == input.ExportJobNameFilter);

        var pagedAndFilteredExportJobExecutions = filteredExportJobExecutions
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var exportJobExecutions = from o in pagedAndFilteredExportJobExecutions
                                  join o1 in _lookupExportJobRepository.GetAll() on o.ExportJobId equals o1.Id into j1
                                  from s1 in j1.DefaultIfEmpty()

                                  select new
                                  {

                                      o.Status,
                                      o.ExecutedAt,
                                      o.CompletedAt,
                                      o.DurationMillisectonds,
                                      o.RowsProcessed,
                                      o.RowsExported,
                                      o.ErrorMessage,
                                      o.LogDetails,
                                      Id = o.Id,
                                      ExportJobName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                                  };

        var totalCount = await filteredExportJobExecutions.CountAsync();

        var dbList = await exportJobExecutions.ToListAsync();
        var results = new List<GetExportJobExecutionForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetExportJobExecutionForViewDto()
            {
                ExportJobExecution = new ExportJobExecutionDto
                {

                    Status = o.Status,
                    ExecutedAt = o.ExecutedAt,
                    CompletedAt = o.CompletedAt,
                    DurationMillisectonds = o.DurationMillisectonds,
                    RowsProcessed = o.RowsProcessed,
                    RowsExported = o.RowsExported,
                    ErrorMessage = o.ErrorMessage,
                    LogDetails = o.LogDetails,
                    Id = o.Id,
                },
                ExportJobName = o.ExportJobName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetExportJobExecutionForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetExportJobExecutionForViewDto> GetExportJobExecutionForView(EntityDto<Guid> input)
    {
        var exportJobExecution = await _exportJobExecutionRepository.GetAsync(input.Id);

        var output = new GetExportJobExecutionForViewDto { ExportJobExecution = ObjectMapper.Map<ExportJobExecutionDto>(exportJobExecution) };

        if (output.ExportJobExecution.ExportJobId != null)
        {
            var _lookupExportJob = await _lookupExportJobRepository.FirstOrDefaultAsync((Guid)output.ExportJobExecution.ExportJobId);
            output.ExportJobName = _lookupExportJob?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobExecutions_Edit)]
    public virtual async Task<GetExportJobExecutionForEditOutput> GetExportJobExecutionForEdit(EntityDto<Guid> input)
    {
        var exportJobExecution = await _exportJobExecutionRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetExportJobExecutionForEditOutput { ExportJobExecution = ObjectMapper.Map<CreateOrEditExportJobExecutionDto>(exportJobExecution) };

        if (output.ExportJobExecution.ExportJobId != null)
        {
            var _lookupExportJob = await _lookupExportJobRepository.FirstOrDefaultAsync((Guid)output.ExportJobExecution.ExportJobId);
            output.ExportJobName = _lookupExportJob?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditExportJobExecutionDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ExportJobExecutions_Create)]
    protected virtual async Task Create(CreateOrEditExportJobExecutionDto input)
    {
        var exportJobExecution = ObjectMapper.Map<ExportJobExecution>(input);

        if (AbpSession.TenantId != null)
        {
            exportJobExecution.TenantId = (int?)AbpSession.TenantId;
        }

        await _exportJobExecutionRepository.InsertAsync(exportJobExecution);

    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobExecutions_Edit)]
    protected virtual async Task Update(CreateOrEditExportJobExecutionDto input)
    {
        var exportJobExecution = await _exportJobExecutionRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, exportJobExecution);

    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobExecutions_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _exportJobExecutionRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetExportJobExecutionsToExcel(GetAllExportJobExecutionsForExcelInput input)
    {

        var filteredExportJobExecutions = (await _exportJobExecutionRepository.GetAllReadonlyAsync())
                    .Include(e => e.ExportJobFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Status.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.LogDetails.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter), e => e.Status.Contains(input.StatusFilter))
                    .WhereIf(input.MinExecutedAtFilter != null, e => e.ExecutedAt >= input.MinExecutedAtFilter)
                    .WhereIf(input.MaxExecutedAtFilter != null, e => e.ExecutedAt <= input.MaxExecutedAtFilter)
                    .WhereIf(input.MinCompletedAtFilter != null, e => e.CompletedAt >= input.MinCompletedAtFilter)
                    .WhereIf(input.MaxCompletedAtFilter != null, e => e.CompletedAt <= input.MaxCompletedAtFilter)
                    .WhereIf(input.MinDurationMillisectondsFilter != null, e => e.DurationMillisectonds >= input.MinDurationMillisectondsFilter)
                    .WhereIf(input.MaxDurationMillisectondsFilter != null, e => e.DurationMillisectonds <= input.MaxDurationMillisectondsFilter)
                    .WhereIf(input.MinRowsProcessedFilter != null, e => e.RowsProcessed >= input.MinRowsProcessedFilter)
                    .WhereIf(input.MaxRowsProcessedFilter != null, e => e.RowsProcessed <= input.MaxRowsProcessedFilter)
                    .WhereIf(input.MinRowsExportedFilter != null, e => e.RowsExported >= input.MinRowsExportedFilter)
                    .WhereIf(input.MaxRowsExportedFilter != null, e => e.RowsExported <= input.MaxRowsExportedFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.LogDetailsFilter), e => e.LogDetails.Contains(input.LogDetailsFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ExportJobNameFilter), e => e.ExportJobFk != null && e.ExportJobFk.Name == input.ExportJobNameFilter)
                    .WhereIf(input.ExportJobIdFilter.HasValue, e => e.ExportJobId == input.ExportJobIdFilter);

        var query = (from o in filteredExportJobExecutions
                     join o1 in _lookupExportJobRepository.GetAll() on o.ExportJobId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new GetExportJobExecutionForViewDto()
                     {
                         ExportJobExecution = new ExportJobExecutionDto
                         {
                             Status = o.Status,
                             ExecutedAt = o.ExecutedAt,
                             CompletedAt = o.CompletedAt,
                             DurationMillisectonds = o.DurationMillisectonds,
                             RowsProcessed = o.RowsProcessed,
                             RowsExported = o.RowsExported,
                             ErrorMessage = o.ErrorMessage,
                             LogDetails = o.LogDetails,
                             ExportJobId = o.ExportJobId,
                             Id = o.Id
                         },
                         ExportJobName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                     });

        var exportJobExecutionListDtos = await query.ToListAsync();

        return await _exportJobExecutionsExcelExporter.ExportToFile(exportJobExecutionListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobExecutions)]
    public async Task<PagedResultDto<ExportJobExecutionExportJobLookupTableDto>> GetAllExportJobForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupExportJobRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var exportJobList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ExportJobExecutionExportJobLookupTableDto>();
        foreach (var exportJob in exportJobList)
        {
            lookupTableDtoList.Add(new ExportJobExecutionExportJobLookupTableDto
            {
                Id = exportJob.Id.ToString(),
                DisplayName = exportJob.Name.ToString()
            });
        }

        return new PagedResultDto<ExportJobExecutionExportJobLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetExportJobExecutionExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ExportJobExecutionDto>());
    }

}
