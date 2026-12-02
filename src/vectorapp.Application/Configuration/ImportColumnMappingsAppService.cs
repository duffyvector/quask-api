using vectorapp.Configuration;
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

[AbpAuthorize(AppPermissions.Pages_ImportColumnMappings)]
public class ImportColumnMappingsAppService : vectorappAppServiceBase, IImportColumnMappingsAppService
{
    private readonly IRepository<ImportColumnMapping, Guid> _importColumnMappingRepository;
    private readonly IRepository<ImportJob, Guid> _lookup_importJobRepository;
    private readonly IRepository<TemplateColumnDefinition, Guid> _lookup_templateColumnDefinitionRepository;

    public ImportColumnMappingsAppService(IRepository<ImportColumnMapping, Guid> importColumnMappingRepository, IRepository<ImportJob, Guid> lookup_importJobRepository, IRepository<TemplateColumnDefinition, Guid> lookup_templateColumnDefinitionRepository)
    {
        _importColumnMappingRepository = importColumnMappingRepository;
        _lookup_importJobRepository = lookup_importJobRepository;
        _lookup_templateColumnDefinitionRepository = lookup_templateColumnDefinitionRepository;

    }

    public virtual async Task<PagedResultDto<GetImportColumnMappingForViewDto>> GetAll(GetAllImportColumnMappingsInput input)
    {

        var filteredImportColumnMappings = _importColumnMappingRepository.GetAll()
                        .Include(e => e.ImportJobFk)
                        .Include(e => e.TemplateColumnDefinitionFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.SourceColumnName.Contains(input.Filter) || e.TargetColumnName.Contains(input.Filter) || e.DataType.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SourceColumnNameFilter), e => e.SourceColumnName.Contains(input.SourceColumnNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TargetColumnNameFilter), e => e.TargetColumnName.Contains(input.TargetColumnNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DataTypeFilter), e => e.DataType.Contains(input.DataTypeFilter))
                        .WhereIf(input.MinRowsProcessedFilter != null, e => e.RowsProcessed >= input.MinRowsProcessedFilter)
                        .WhereIf(input.MaxRowsProcessedFilter != null, e => e.RowsProcessed <= input.MaxRowsProcessedFilter)
                        .WhereIf(input.MinValidationErrorsFilter != null, e => e.ValidationErrors >= input.MinValidationErrorsFilter)
                        .WhereIf(input.MaxValidationErrorsFilter != null, e => e.ValidationErrors <= input.MaxValidationErrorsFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ImportJobFilenameFilter), e => e.ImportJobFk != null && e.ImportJobFk.Filename == input.ImportJobFilenameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TemplateColumnDefinitionSourceColumnNameFilter), e => e.TemplateColumnDefinitionFk != null && e.TemplateColumnDefinitionFk.SourceColumnName == input.TemplateColumnDefinitionSourceColumnNameFilter);

        var pagedAndFilteredImportColumnMappings = filteredImportColumnMappings
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var importColumnMappings = from o in pagedAndFilteredImportColumnMappings
                                   join o1 in _lookup_importJobRepository.GetAll() on o.ImportJobId equals o1.Id into j1
                                   from s1 in j1.DefaultIfEmpty()

                                   join o2 in _lookup_templateColumnDefinitionRepository.GetAll() on o.TemplateColumnDefinitionId equals o2.Id into j2
                                   from s2 in j2.DefaultIfEmpty()

                                   select new
                                   {

                                       o.SourceColumnName,
                                       o.TargetColumnName,
                                       o.DataType,
                                       o.RowsProcessed,
                                       o.ValidationErrors,
                                       Id = o.Id,
                                       ImportJobFilename = s1 == null || s1.Filename == null ? "" : s1.Filename.ToString(),
                                       TemplateColumnDefinitionSourceColumnName = s2 == null || s2.SourceColumnName == null ? "" : s2.SourceColumnName.ToString()
                                   };

        var totalCount = await filteredImportColumnMappings.CountAsync();

        var dbList = await importColumnMappings.ToListAsync();
        var results = new List<GetImportColumnMappingForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetImportColumnMappingForViewDto()
            {
                ImportColumnMapping = new ImportColumnMappingDto
                {

                    SourceColumnName = o.SourceColumnName,
                    TargetColumnName = o.TargetColumnName,
                    DataType = o.DataType,
                    RowsProcessed = o.RowsProcessed,
                    ValidationErrors = o.ValidationErrors,
                    Id = o.Id,
                },
                ImportJobFilename = o.ImportJobFilename,
                TemplateColumnDefinitionSourceColumnName = o.TemplateColumnDefinitionSourceColumnName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetImportColumnMappingForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetImportColumnMappingForViewDto> GetImportColumnMappingForView(EntityDto<Guid> input)
    {
        var importColumnMapping = await _importColumnMappingRepository.GetAsync(input.Id);

        var output = new GetImportColumnMappingForViewDto { ImportColumnMapping = ObjectMapper.Map<ImportColumnMappingDto>(importColumnMapping) };

        if (output.ImportColumnMapping.ImportJobId != null)
        {
            var _lookupImportJob = await _lookup_importJobRepository.FirstOrDefaultAsync((Guid)output.ImportColumnMapping.ImportJobId);
            output.ImportJobFilename = _lookupImportJob?.Filename.ToString();
        }

        if (output.ImportColumnMapping.TemplateColumnDefinitionId != null)
        {
            var _lookupTemplateColumnDefinition = await _lookup_templateColumnDefinitionRepository.FirstOrDefaultAsync((Guid)output.ImportColumnMapping.TemplateColumnDefinitionId);
            output.TemplateColumnDefinitionSourceColumnName = _lookupTemplateColumnDefinition?.SourceColumnName.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ImportColumnMappings_Edit)]
    public virtual async Task<GetImportColumnMappingForEditOutput> GetImportColumnMappingForEdit(EntityDto<Guid> input)
    {
        var importColumnMapping = await _importColumnMappingRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetImportColumnMappingForEditOutput { ImportColumnMapping = ObjectMapper.Map<CreateOrEditImportColumnMappingDto>(importColumnMapping) };

        if (output.ImportColumnMapping.ImportJobId != null)
        {
            var _lookupImportJob = await _lookup_importJobRepository.FirstOrDefaultAsync((Guid)output.ImportColumnMapping.ImportJobId);
            output.ImportJobFilename = _lookupImportJob?.Filename.ToString();
        }

        if (output.ImportColumnMapping.TemplateColumnDefinitionId != null)
        {
            var _lookupTemplateColumnDefinition = await _lookup_templateColumnDefinitionRepository.FirstOrDefaultAsync((Guid)output.ImportColumnMapping.TemplateColumnDefinitionId);
            output.TemplateColumnDefinitionSourceColumnName = _lookupTemplateColumnDefinition?.SourceColumnName.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditImportColumnMappingDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ImportColumnMappings_Create)]
    protected virtual async Task Create(CreateOrEditImportColumnMappingDto input)
    {
        var importColumnMapping = ObjectMapper.Map<ImportColumnMapping>(input);

        if (AbpSession.TenantId != null)
        {
            importColumnMapping.TenantId = (int?)AbpSession.TenantId;
        }

        await _importColumnMappingRepository.InsertAsync(importColumnMapping);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportColumnMappings_Edit)]
    protected virtual async Task Update(CreateOrEditImportColumnMappingDto input)
    {
        var importColumnMapping = await _importColumnMappingRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, importColumnMapping);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportColumnMappings_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _importColumnMappingRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_ImportColumnMappings)]
    public async Task<PagedResultDto<ImportColumnMappingImportJobLookupTableDto>> GetAllImportJobForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_importJobRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Filename != null && e.Filename.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var importJobList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ImportColumnMappingImportJobLookupTableDto>();
        foreach (var importJob in importJobList)
        {
            lookupTableDtoList.Add(new ImportColumnMappingImportJobLookupTableDto
            {
                Id = importJob.Id.ToString(),
                DisplayName = importJob.Filename.ToString()
            });
        }

        return new PagedResultDto<ImportColumnMappingImportJobLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_ImportColumnMappings)]
    public async Task<PagedResultDto<ImportColumnMappingTemplateColumnDefinitionLookupTableDto>> GetAllTemplateColumnDefinitionForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_templateColumnDefinitionRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.SourceColumnName != null && e.SourceColumnName.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var templateColumnDefinitionList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ImportColumnMappingTemplateColumnDefinitionLookupTableDto>();
        foreach (var templateColumnDefinition in templateColumnDefinitionList)
        {
            lookupTableDtoList.Add(new ImportColumnMappingTemplateColumnDefinitionLookupTableDto
            {
                Id = templateColumnDefinition.Id.ToString(),
                DisplayName = templateColumnDefinition.SourceColumnName.ToString()
            });
        }

        return new PagedResultDto<ImportColumnMappingTemplateColumnDefinitionLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}