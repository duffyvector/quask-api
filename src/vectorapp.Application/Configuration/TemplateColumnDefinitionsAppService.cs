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

[AbpAuthorize(AppPermissions.Pages_TemplateColumnDefinitions)]
public class TemplateColumnDefinitionsAppService : vectorappAppServiceBase, ITemplateColumnDefinitionsAppService
{
    private readonly IRepository<TemplateColumnDefinition, Guid> _templateColumnDefinitionRepository;
    private readonly IRepository<ImportTemplate, Guid> _lookup_importTemplateRepository;

    public TemplateColumnDefinitionsAppService(IRepository<TemplateColumnDefinition, Guid> templateColumnDefinitionRepository, IRepository<ImportTemplate, Guid> lookup_importTemplateRepository)
    {
        _templateColumnDefinitionRepository = templateColumnDefinitionRepository;
        _lookup_importTemplateRepository = lookup_importTemplateRepository;

    }

    public virtual async Task<PagedResultDto<GetTemplateColumnDefinitionForViewDto>> GetAll(GetAllTemplateColumnDefinitionsInput input)
    {

        var filteredTemplateColumnDefinitions = _templateColumnDefinitionRepository.GetAll()
                        .Include(e => e.ImportTemplateFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.SourceColumnName.Contains(input.Filter) || e.TargetColumnName.Contains(input.Filter) || e.DataType.Contains(input.Filter) || e.ValidationRule.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SourceColumnNameFilter), e => e.SourceColumnName.Contains(input.SourceColumnNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TargetColumnNameFilter), e => e.TargetColumnName.Contains(input.TargetColumnNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DataTypeFilter), e => e.DataType.Contains(input.DataTypeFilter))
                        .WhereIf(input.ImportTemplateIdFilter.HasValue, e => (input.ImportTemplateIdFilter == e.ImportTemplateId))
                        .WhereIf(input.IsNullableFilter.HasValue && input.IsNullableFilter > -1, e => (input.IsNullableFilter == 1 && e.IsNullable) || (input.IsNullableFilter == 0 && !e.IsNullable))
                        .WhereIf(input.IsKeyFilter.HasValue && input.IsKeyFilter > -1, e => (input.IsKeyFilter == 1 && e.IsKey) || (input.IsKeyFilter == 0 && !e.IsKey));

        var pagedAndFilteredTemplateColumnDefinitions = filteredTemplateColumnDefinitions
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var templateColumnDefinitions = from o in pagedAndFilteredTemplateColumnDefinitions
                                        join o1 in _lookup_importTemplateRepository.GetAll() on o.ImportTemplateId equals o1.Id into j1
                                        from s1 in j1.DefaultIfEmpty()

                                        select new
                                        {

                                            o.SourceColumnName,
                                            o.TargetColumnName,
                                            o.DataType,
                                            o.IsNullable,
                                            o.IsKey,
                                            o.ColumnOrder,
                                            Id = o.Id,
                                            ImportTemplateName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                                        };

        var totalCount = await filteredTemplateColumnDefinitions.CountAsync();

        var dbList = await templateColumnDefinitions.ToListAsync();
        var results = new List<GetTemplateColumnDefinitionForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetTemplateColumnDefinitionForViewDto()
            {
                TemplateColumnDefinition = new TemplateColumnDefinitionDto
                {

                    SourceColumnName = o.SourceColumnName,
                    TargetColumnName = o.TargetColumnName,
                    DataType = o.DataType,
                    IsNullable = o.IsNullable,
                    IsKey = o.IsKey,
                    ColumnOrder = o.ColumnOrder,
                    Id = o.Id,
                },
                ImportTemplateName = o.ImportTemplateName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetTemplateColumnDefinitionForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetTemplateColumnDefinitionForViewDto> GetTemplateColumnDefinitionForView(EntityDto<Guid> input)
    {
        var templateColumnDefinition = await _templateColumnDefinitionRepository.GetAsync(input.Id);

        var output = new GetTemplateColumnDefinitionForViewDto { TemplateColumnDefinition = ObjectMapper.Map<TemplateColumnDefinitionDto>(templateColumnDefinition) };

        if (output.TemplateColumnDefinition.ImportTemplateId != null)
        {
            var _lookupImportTemplate = await _lookup_importTemplateRepository.FirstOrDefaultAsync((Guid)output.TemplateColumnDefinition.ImportTemplateId);
            output.ImportTemplateName = _lookupImportTemplate?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_TemplateColumnDefinitions_Edit)]
    public virtual async Task<GetTemplateColumnDefinitionForEditOutput> GetTemplateColumnDefinitionForEdit(EntityDto<Guid> input)
    {
        var templateColumnDefinition = await _templateColumnDefinitionRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetTemplateColumnDefinitionForEditOutput { TemplateColumnDefinition = ObjectMapper.Map<CreateOrEditTemplateColumnDefinitionDto>(templateColumnDefinition) };

        if (output.TemplateColumnDefinition.ImportTemplateId != null)
        {
            var _lookupImportTemplate = await _lookup_importTemplateRepository.FirstOrDefaultAsync((Guid)output.TemplateColumnDefinition.ImportTemplateId);
            output.ImportTemplateName = _lookupImportTemplate?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditTemplateColumnDefinitionDto input)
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

    [AbpAuthorize(AppPermissions.Pages_TemplateColumnDefinitions_Create)]
    protected virtual async Task Create(CreateOrEditTemplateColumnDefinitionDto input)
    {
        var templateColumnDefinition = ObjectMapper.Map<TemplateColumnDefinition>(input);

        if (AbpSession.TenantId != null)
        {
            templateColumnDefinition.TenantId = (int?)AbpSession.TenantId;
        }

        await _templateColumnDefinitionRepository.InsertAsync(templateColumnDefinition);

    }

    [AbpAuthorize(AppPermissions.Pages_TemplateColumnDefinitions_Edit)]
    protected virtual async Task Update(CreateOrEditTemplateColumnDefinitionDto input)
    {
        var templateColumnDefinition = await _templateColumnDefinitionRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, templateColumnDefinition);

    }

    [AbpAuthorize(AppPermissions.Pages_TemplateColumnDefinitions_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _templateColumnDefinitionRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_TemplateColumnDefinitions)]
    public async Task<PagedResultDto<TemplateColumnDefinitionImportTemplateLookupTableDto>> GetAllImportTemplateForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_importTemplateRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var importTemplateList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<TemplateColumnDefinitionImportTemplateLookupTableDto>();
        foreach (var importTemplate in importTemplateList)
        {
            lookupTableDtoList.Add(new TemplateColumnDefinitionImportTemplateLookupTableDto
            {
                Id = importTemplate.Id.ToString(),
                DisplayName = importTemplate.Name.ToString()
            });
        }

        return new PagedResultDto<TemplateColumnDefinitionImportTemplateLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}