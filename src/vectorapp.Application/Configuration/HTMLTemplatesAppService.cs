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
using vectorapp.ReferenceData;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_HTMLTemplates)]
public class HTMLTemplatesAppService(

                IRepository<HTMLTemplate, Guid> htmlTemplateRepository

                        , IReferenceDataCacheManager referenceDataCacheManager

                        , IRepository<ExportJob, Guid> lookupExportJobRepository
                        , IRepository<TemplateRecordType, Guid> lookupTemplateRecordTypeRepository
                        , IRepository<AssetRepo, Guid> assetRepoRepository

                )
             : vectorappAppServiceBase, IHTMLTemplatesAppService
{

    private readonly IRepository<HTMLTemplate, Guid> _htmlTemplateRepository = htmlTemplateRepository;
    private readonly IReferenceDataCacheManager _referenceDataCacheManager = referenceDataCacheManager;

    private readonly IRepository<ExportJob, Guid> _lookupExportJobRepository = lookupExportJobRepository;
    private readonly IRepository<TemplateRecordType, Guid> _lookupTemplateRecordTypeRepository = lookupTemplateRecordTypeRepository;
    private readonly IRepository<AssetRepo, Guid> _assetRepoRepository = assetRepoRepository;

    public virtual async Task<PagedResultDto<GetHTMLTemplateForViewDto>> GetAll(GetAllHTMLTemplatesInput input)
    {

        var filteredHTMLTemplates = _htmlTemplateRepository.GetAll()
                        .Include(e => e.TemplateRecordTypeFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.HTML.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.HTMLFilter), e => e.HTML.Contains(input.HTMLFilter));

        var pagedAndFilteredHTMLTemplates = filteredHTMLTemplates
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var htmlTemplates = from o in pagedAndFilteredHTMLTemplates
                            join o2 in _lookupTemplateRecordTypeRepository.GetAll() on o.TemplateRecordTypeId equals o2.Id into j2
                            from s2 in j2.DefaultIfEmpty()
                            select new
                            {

                                o.Name,
                                o.HTML,
                                Id = o.Id,
                                Json = o.Json,
                                IsActive = o.IsActive,
                                IsAutomated = o.IsAutomated,
                                TemplateRecordTypeName = s2 == null || s2.Name == null ? "" : s2.Name.ToString()
                            };

        var totalCount = await filteredHTMLTemplates.CountAsync();

        var dbList = await htmlTemplates.ToListAsync();
        var results = new List<GetHTMLTemplateForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetHTMLTemplateForViewDto()
            {
                HTMLTemplate = new HTMLTemplateDto
                {

                    Name = o.Name,
                    HTML = o.HTML,
                    Id = o.Id,
                    Json = o.Json,
                    IsActive = o.IsActive,
                    IsAutomated = o.IsAutomated
                },
                TemplateRecordTypeName = o.TemplateRecordTypeName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetHTMLTemplateForViewDto>(
            totalCount,
            results
        );

    }

    [AbpAuthorize(AppPermissions.Pages_HTMLTemplates_Edit)]
    public virtual async Task<GetHTMLTemplateForEditOutput> GetHTMLTemplateForEdit(EntityDto<Guid> input)
    {
        var htmlTemplate = await _htmlTemplateRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetHTMLTemplateForEditOutput { HTMLTemplate = ObjectMapper.Map<CreateOrEditHTMLTemplateDto>(htmlTemplate) };

        if (output.HTMLTemplate.ExportJobId != null)
        {
            var _lookupExportJob = await _lookupExportJobRepository.FirstOrDefaultAsync((Guid)output.HTMLTemplate.ExportJobId);
            output.ExportJobName = _lookupExportJob?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditHTMLTemplateDto input)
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

    [AbpAuthorize(AppPermissions.Pages_HTMLTemplates_Create)]
    protected virtual async Task Create(CreateOrEditHTMLTemplateDto input)
    {
        var htmlTemplate = ObjectMapper.Map<HTMLTemplate>(input);

        if (AbpSession.TenantId != null)
        {
            htmlTemplate.TenantId = (int?)AbpSession.TenantId;
        }

        await _htmlTemplateRepository.InsertAsync(htmlTemplate);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);

    }

    [AbpAuthorize(AppPermissions.Pages_HTMLTemplates_Edit)]
    protected virtual async Task Update(CreateOrEditHTMLTemplateDto input)
    {
        var htmlTemplate = await _htmlTemplateRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, htmlTemplate);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);

    }

    [AbpAuthorize(AppPermissions.Pages_HTMLTemplates_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _htmlTemplateRepository.DeleteAsync(input.Id);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
    }

    [AbpAuthorize(AppPermissions.Pages_HTMLTemplates)]
    public virtual async Task<List<HTMLTemplateAssetImageDto>> GetAssetImages()
    {
        return await _assetRepoRepository.GetAll()
            .Where(asset =>
                asset.Url != null &&
                asset.Url != "" &&
                asset.ContentType != null &&
                asset.ContentType.StartsWith("image/"))
            .OrderBy(asset => asset.Name)
            .Select(asset => new HTMLTemplateAssetImageDto
            {
                Id = asset.Id,
                Name = asset.Name,
                Url = asset.Url,
                ContentType = asset.ContentType,
                Category = asset.Category
            })
            .ToListAsync();
    }

    [AbpAuthorize(AppPermissions.Pages_HTMLTemplates)]
    public async Task<PagedResultDto<HTMLTemplateExportJobLookupTableDto>> GetAllExportJobForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupExportJobRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var exportJobList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<HTMLTemplateExportJobLookupTableDto>();
        foreach (var exportJob in exportJobList)
        {
            lookupTableDtoList.Add(new HTMLTemplateExportJobLookupTableDto
            {
                Id = exportJob.Id.ToString(),
                DisplayName = exportJob.Name.ToString()
            });
        }

        return new PagedResultDto<HTMLTemplateExportJobLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}