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

[AbpAuthorize(AppPermissions.Pages_AgentTopics)]
public class AgentTopicsAppService(

                IRepository<AgentTopic, Guid> agentTopicRepository

                        , IRepository<Dataset, Guid> lookupDatasetRepository

                )
             : vectorappAppServiceBase, IAgentTopicsAppService
{

    private readonly IRepository<AgentTopic, Guid> _agentTopicRepository = agentTopicRepository;

    private readonly IRepository<Dataset, Guid> _lookupDatasetRepository = lookupDatasetRepository;

    public virtual async Task<PagedResultDto<GetAgentTopicForViewDto>> GetAll(GetAllAgentTopicsInput input)
    {
        var agentHandlerTypeFilter = input.AgentHandlerTypeFilter.HasValue
                        ? (AgentHandlerTypeEnum)input.AgentHandlerTypeFilter
                        : default;

        var filteredAgentTopics = _agentTopicRepository.GetAll()
                        .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.TopicName.Contains(input.Filter) || e.IntentDescription.Contains(input.Filter) || e.RagScoptTags.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TopicNameFilter), e => e.TopicName.Contains(input.TopicNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.IntentDescriptionFilter), e => e.IntentDescription.Contains(input.IntentDescriptionFilter))
                        .WhereIf(input.AgentHandlerTypeFilter.HasValue && input.AgentHandlerTypeFilter > -1, e => e.AgentHandlerType == agentHandlerTypeFilter)
                        .WhereIf(input.MinPriorityFilter != null, e => e.Priority >= input.MinPriorityFilter)
                        .WhereIf(input.MaxPriorityFilter != null, e => e.Priority <= input.MaxPriorityFilter)
                        .WhereIf(input.IsEnabledFilter.HasValue && input.IsEnabledFilter > -1, e => (input.IsEnabledFilter == 1 && e.IsEnabled) || (input.IsEnabledFilter == 0 && !e.IsEnabled))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.RagScoptTagsFilter), e => e.RagScoptTags.Contains(input.RagScoptTagsFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter);

        var pagedAndFilteredAgentTopics = filteredAgentTopics
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var agentTopics = from o in pagedAndFilteredAgentTopics
                          join o1 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                          from s1 in j1.DefaultIfEmpty()

                          select new
                          {

                              o.TopicName,
                              o.IntentDescription,
                              o.AgentHandlerType,
                              o.Priority,
                              o.IsEnabled,
                              o.RagScoptTags,
                              Id = o.Id,
                              DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                          };

        var totalCount = await filteredAgentTopics.CountAsync();

        var dbList = await agentTopics.ToListAsync();
        var results = new List<GetAgentTopicForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetAgentTopicForViewDto()
            {
                AgentTopic = new AgentTopicDto
                {

                    TopicName = o.TopicName,
                    IntentDescription = o.IntentDescription,
                    AgentHandlerType = o.AgentHandlerType,
                    Priority = o.Priority,
                    IsEnabled = o.IsEnabled,
                    RagScoptTags = o.RagScoptTags,
                    Id = o.Id,
                },
                DatasetName = o.DatasetName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetAgentTopicForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetAgentTopicForViewDto> GetAgentTopicForView(EntityDto<Guid> input)
    {
        var agentTopic = await _agentTopicRepository.GetAsync(input.Id);

        var output = new GetAgentTopicForViewDto { AgentTopic = ObjectMapper.Map<AgentTopicDto>(agentTopic) };

        if (output.AgentTopic.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.AgentTopic.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopics_Edit)]
    public virtual async Task<GetAgentTopicForEditOutput> GetAgentTopicForEdit(EntityDto<Guid> input)
    {
        var agentTopic = await _agentTopicRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetAgentTopicForEditOutput { AgentTopic = ObjectMapper.Map<CreateOrEditAgentTopicDto>(agentTopic) };

        if (output.AgentTopic.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.AgentTopic.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditAgentTopicDto input)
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

    [AbpAuthorize(AppPermissions.Pages_AgentTopics_Create)]
    protected virtual async Task Create(CreateOrEditAgentTopicDto input)
    {
        var agentTopic = ObjectMapper.Map<AgentTopic>(input);

        if (AbpSession.TenantId != null)
        {
            agentTopic.TenantId = (int?)AbpSession.TenantId;
        }

        await _agentTopicRepository.InsertAsync(agentTopic);

    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopics_Edit)]
    protected virtual async Task Update(CreateOrEditAgentTopicDto input)
    {
        var agentTopic = await _agentTopicRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, agentTopic);

    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopics_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _agentTopicRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopics)]
    public async Task<PagedResultDto<AgentTopicDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupDatasetRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<AgentTopicDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new AgentTopicDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<AgentTopicDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}