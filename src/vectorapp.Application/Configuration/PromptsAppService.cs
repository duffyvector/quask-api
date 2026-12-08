using vectorapp.Configuration;
using vectorapp.Chat;
using vectorapp.crm;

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

[AbpAuthorize(AppPermissions.Pages_Prompts)]
public class PromptsAppService : vectorappAppServiceBase, IPromptsAppService
{
    private readonly IRepository<Prompt, Guid> _promptRepository;
    private readonly IPromptsExcelExporter _promptsExcelExporter;
    private readonly IRepository<Dataset, Guid> _lookup_datasetRepository;

    private readonly IRepository<Contact, Guid> _lookupContactRepository;

    public PromptsAppService(
        IRepository<Prompt, Guid> promptRepository,
        IPromptsExcelExporter promptsExcelExporter,
        IRepository<Dataset, Guid> lookup_datasetRepository,
        IRepository<Contact, Guid> lookupContactRepository)
    {
        _promptRepository = promptRepository;
        _promptsExcelExporter = promptsExcelExporter;
        _lookup_datasetRepository = lookup_datasetRepository;
        _lookupContactRepository = lookupContactRepository;
    }

    public virtual async Task<PagedResultDto<GetPromptForViewDto>> GetAll(GetAllPromptsInput input)
    {

        var filteredPrompts = _promptRepository.GetAll()
                        .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.UserPrompt.Contains(input.Filter) || e.Command.Contains(input.Filter) || e.ResultSet.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.UserPromptFilter), e => e.UserPrompt.Contains(input.UserPromptFilter))
                        .WhereIf(input.DatasetIdFilter != null, e => e.DatasetId == input.DatasetIdFilter)
                        .WhereIf(input.ContactIdFilter != null, e => e.ContactId == input.ContactIdFilter);

        var pagedAndFilteredPrompts = filteredPrompts
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var prompts = from o in pagedAndFilteredPrompts
                      join o1 in _lookup_datasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                      from s1 in j1.DefaultIfEmpty()
                      join o2 in _lookupContactRepository.GetAll() on o.ContactId equals o2.Id into j2
                      from s2 in j2.DefaultIfEmpty()

                      select new
                      {

                          o.UserPrompt,
                          o.DatasetId,
                          o.ContactId,
                          o.ProvidedImagesJson,
                          Id = o.Id,
                          DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                          ContactFirstName = s2 == null ? "" : s2.FirstName,
                          ContactLastName = s2 == null ? "" : s2.LastName,
                          CreationTime = o.CreationTime
                      };

        var totalCount = await filteredPrompts.CountAsync();

        var dbList = await prompts.ToListAsync();
        var results = new List<GetPromptForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetPromptForViewDto()
            {
                Prompt = new PromptDto
                {

                    UserPrompt = o.UserPrompt,
                    DatasetId = o.DatasetId,
                    ContactId = o.ContactId,
                    Id = o.Id,
                },
                DatasetName = o.DatasetName,
                ContactDisplayName = $"{o.ContactFirstName} {o.ContactLastName}".Trim(),
                CreationTime = o.CreationTime,
                Images = ProvidedImageJson.Deserialize(o.ProvidedImagesJson)
            };

            results.Add(res);
        }

        return new PagedResultDto<GetPromptForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetPromptForViewDto> GetPromptForView(EntityDto<Guid> input)
    {
        var prompt = await _promptRepository.GetAsync(input.Id);

        var output = new GetPromptForViewDto
        {
            Prompt = ObjectMapper.Map<PromptDto>(prompt),
            Images = ProvidedImageJson.Deserialize(prompt.ProvidedImagesJson)
        };

        if (output.Prompt.DatasetId != null)
        {
            var _lookupDataset = await _lookup_datasetRepository.FirstOrDefaultAsync((Guid)output.Prompt.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_Prompts_Edit)]
    public virtual async Task<GetPromptForEditOutput> GetPromptForEdit(EntityDto<Guid> input)
    {
        var prompt = await _promptRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetPromptForEditOutput { Prompt = ObjectMapper.Map<CreateOrEditPromptDto>(prompt) };

        if (output.Prompt.DatasetId != null)
        {
            var _lookupDataset = await _lookup_datasetRepository.FirstOrDefaultAsync((Guid)output.Prompt.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditPromptDto input)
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

    [AbpAuthorize(AppPermissions.Pages_Prompts_Create)]
    protected virtual async Task Create(CreateOrEditPromptDto input)
    {
        var prompt = ObjectMapper.Map<Prompt>(input);

        if (AbpSession.TenantId != null)
        {
            prompt.TenantId = (int?)AbpSession.TenantId;
        }

        await _promptRepository.InsertAsync(prompt);

    }

    [AbpAuthorize(AppPermissions.Pages_Prompts_Edit)]
    protected virtual async Task Update(CreateOrEditPromptDto input)
    {
        var prompt = await _promptRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, prompt);

    }

    [AbpAuthorize(AppPermissions.Pages_Prompts_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _promptRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetPromptsToExcel(GetAllPromptsForExcelInput input)
    {

        var filteredPrompts = (await _promptRepository.GetAllReadonlyAsync())
                    .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.UserPrompt.Contains(input.Filter) || e.Command.Contains(input.Filter) || e.ResultSet.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.UserPromptFilter), e => e.UserPrompt.Contains(input.UserPromptFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter)
                    .WhereIf(input.DatasetIdFilter.HasValue, e => e.DatasetId == input.DatasetIdFilter);

        var query = (from o in filteredPrompts
                     join o1 in _lookup_datasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new GetPromptForViewDto()
                     {
                         Prompt = new PromptDto
                         {
                             UserPrompt = o.UserPrompt,
                             DatasetId = o.DatasetId,
                             Id = o.Id
                         },
                         DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                     });

        var promptListDtos = await query.ToListAsync();

        return await _promptsExcelExporter.ExportToFile(promptListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_Prompts)]
    public async Task<PagedResultDto<PromptDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_datasetRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<PromptDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new PromptDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<PromptDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetPromptExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<PromptDto>());
    }

}