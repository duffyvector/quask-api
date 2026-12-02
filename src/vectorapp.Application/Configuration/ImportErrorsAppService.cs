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

[AbpAuthorize(AppPermissions.Pages_ImportErrors)]
public class ImportErrorsAppService : vectorappAppServiceBase, IImportErrorsAppService
{
    private readonly IRepository<ImportError, Guid> _importErrorRepository;
    private readonly IImportErrorsExcelExporter _importErrorsExcelExporter;
    private readonly IRepository<ImportJob, Guid> _lookup_importJobRepository;

    public ImportErrorsAppService(IRepository<ImportError, Guid> importErrorRepository, IImportErrorsExcelExporter importErrorsExcelExporter, IRepository<ImportJob, Guid> lookup_importJobRepository)
    {
        _importErrorRepository = importErrorRepository;
        _importErrorsExcelExporter = importErrorsExcelExporter;
        _lookup_importJobRepository = lookup_importJobRepository;

    }

    public virtual async Task<PagedResultDto<GetImportErrorForViewDto>> GetAll(GetAllImportErrorsInput input)
    {

        var filteredImportErrors = _importErrorRepository.GetAll()
                        .Include(e => e.ImportJobFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ErrorMessage.Contains(input.Filter) || e.RowData.Contains(input.Filter))
                        .WhereIf(input.MinRowNumberFilter != null, e => e.RowNumber >= input.MinRowNumberFilter)
                        .WhereIf(input.MaxRowNumberFilter != null, e => e.RowNumber <= input.MaxRowNumberFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.RowDataFilter), e => e.RowData.Contains(input.RowDataFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ImportJobFilenameFilter), e => e.ImportJobFk != null && e.ImportJobFk.Filename == input.ImportJobFilenameFilter)
                        .WhereIf(input.ImportTemplateIdFilter.HasValue, e => e.ImportJobFk != null && e.ImportJobFk.ImportTemplateId == input.ImportTemplateIdFilter);

        var pagedAndFilteredImportErrors = filteredImportErrors
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var importErrors = from o in pagedAndFilteredImportErrors
                           join o1 in _lookup_importJobRepository.GetAll() on o.ImportJobId equals o1.Id into j1
                           from s1 in j1.DefaultIfEmpty()

                           select new
                           {

                               o.RowNumber,
                               o.ErrorMessage,
                               o.RowData,
                               Id = o.Id,
                               ImportJobFilename = s1 == null || s1.Filename == null ? "" : s1.Filename.ToString()
                           };

        var totalCount = await filteredImportErrors.CountAsync();

        var dbList = await importErrors.ToListAsync();
        var results = new List<GetImportErrorForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetImportErrorForViewDto()
            {
                ImportError = new ImportErrorDto
                {

                    RowNumber = o.RowNumber,
                    ErrorMessage = o.ErrorMessage,
                    RowData = o.RowData,
                    Id = o.Id,
                },
                ImportJobFilename = o.ImportJobFilename
            };

            results.Add(res);
        }

        return new PagedResultDto<GetImportErrorForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetImportErrorForViewDto> GetImportErrorForView(EntityDto<Guid> input)
    {
        var importError = await _importErrorRepository.GetAsync(input.Id);

        var output = new GetImportErrorForViewDto { ImportError = ObjectMapper.Map<ImportErrorDto>(importError) };

        if (output.ImportError.ImportJobId != null)
        {
            var _lookupImportJob = await _lookup_importJobRepository.FirstOrDefaultAsync((Guid)output.ImportError.ImportJobId);
            output.ImportJobFilename = _lookupImportJob?.Filename.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ImportErrors_Edit)]
    public virtual async Task<GetImportErrorForEditOutput> GetImportErrorForEdit(EntityDto<Guid> input)
    {
        var importError = await _importErrorRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetImportErrorForEditOutput { ImportError = ObjectMapper.Map<CreateOrEditImportErrorDto>(importError) };

        if (output.ImportError.ImportJobId != null)
        {
            var _lookupImportJob = await _lookup_importJobRepository.FirstOrDefaultAsync((Guid)output.ImportError.ImportJobId);
            output.ImportJobFilename = _lookupImportJob?.Filename.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditImportErrorDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ImportErrors_Create)]
    protected virtual async Task Create(CreateOrEditImportErrorDto input)
    {
        var importError = ObjectMapper.Map<ImportError>(input);

        if (AbpSession.TenantId != null)
        {
            importError.TenantId = (int?)AbpSession.TenantId;
        }

        await _importErrorRepository.InsertAsync(importError);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportErrors_Edit)]
    protected virtual async Task Update(CreateOrEditImportErrorDto input)
    {
        var importError = await _importErrorRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, importError);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportErrors_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _importErrorRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetImportErrorsToExcel(GetAllImportErrorsForExcelInput input)
    {

        var filteredImportErrors = (await _importErrorRepository.GetAllReadonlyAsync())
                    .Include(e => e.ImportJobFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ErrorMessage.Contains(input.Filter) || e.RowData.Contains(input.Filter))
                    .WhereIf(input.MinRowNumberFilter != null, e => e.RowNumber >= input.MinRowNumberFilter)
                    .WhereIf(input.MaxRowNumberFilter != null, e => e.RowNumber <= input.MaxRowNumberFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.RowDataFilter), e => e.RowData.Contains(input.RowDataFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ImportJobFilenameFilter), e => e.ImportJobFk != null && e.ImportJobFk.Filename == input.ImportJobFilenameFilter)
                    .WhereIf(input.ImportJobIdFilter.HasValue, e => e.ImportJobId == input.ImportJobIdFilter);

        var query = (from o in filteredImportErrors
                     join o1 in _lookup_importJobRepository.GetAll() on o.ImportJobId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new GetImportErrorForViewDto()
                     {
                         ImportError = new ImportErrorDto
                         {
                             RowNumber = o.RowNumber,
                             ErrorMessage = o.ErrorMessage,
                             RowData = o.RowData,
                             ImportJobId = o.ImportJobId,
                             Id = o.Id
                         },
                         ImportJobFilename = s1 == null || s1.Filename == null ? "" : s1.Filename.ToString()
                     });

        var importErrorListDtos = await query.ToListAsync();

        return await _importErrorsExcelExporter.ExportToFile(importErrorListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_ImportErrors)]
    public async Task<PagedResultDto<ImportErrorImportJobLookupTableDto>> GetAllImportJobForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_importJobRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Filename != null && e.Filename.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var importJobList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ImportErrorImportJobLookupTableDto>();
        foreach (var importJob in importJobList)
        {
            lookupTableDtoList.Add(new ImportErrorImportJobLookupTableDto
            {
                Id = importJob.Id.ToString(),
                DisplayName = importJob.Filename.ToString()
            });
        }

        return new PagedResultDto<ImportErrorImportJobLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetImportErrorExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ImportErrorDto>());
    }

}