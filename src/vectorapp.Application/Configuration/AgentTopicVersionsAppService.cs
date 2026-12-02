using vectorapp.Configuration;
using vectorapp.Authorization.Users;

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

[AbpAuthorize(AppPermissions.Pages_AgentTopicVersions)]
public class AgentTopicVersionsAppService(

                IRepository<AgentTopicVersion, Guid> agentTopicVersionRepository

                        , IRepository<AgentTopic, Guid> lookupAgentTopicRepository

                        , IRepository<Dataset, Guid> lookupDatasetRepository

                        , IRepository<User, long> lookupUserRepository

                )
             : vectorappAppServiceBase, IAgentTopicVersionsAppService
{

    private readonly IRepository<AgentTopicVersion, Guid> _agentTopicVersionRepository = agentTopicVersionRepository;

    private readonly IRepository<AgentTopic, Guid> _lookupAgentTopicRepository = lookupAgentTopicRepository;

    private readonly IRepository<Dataset, Guid> _lookupDatasetRepository = lookupDatasetRepository;

    private readonly IRepository<User, long> _lookupUserRepository = lookupUserRepository;

    public virtual async Task<PagedResultDto<GetAgentTopicVersionForViewDto>> GetAll(GetAllAgentTopicVersionsInput input)
    {
        var topicVersionStatusFilter = input.TopicVersionStatusFilter.HasValue
                        ? (TopicVersionStatusEnum)input.TopicVersionStatusFilter
                        : default;

        var filteredAgentTopicVersions = _agentTopicVersionRepository.GetAll()
                        .Include(e => e.AgentTopicFk)
                        .Include(e => e.DatasetFk)
                        .Include(e => e.PublishedUserFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.FlowDefinition.Contains(input.Filter))
                        .WhereIf(input.MinVersionFilter != null, e => e.Version >= input.MinVersionFilter)
                        .WhereIf(input.MaxVersionFilter != null, e => e.Version <= input.MaxVersionFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FlowDefinitionFilter), e => e.FlowDefinition.Contains(input.FlowDefinitionFilter))
                        .WhereIf(input.TopicVersionStatusFilter.HasValue && input.TopicVersionStatusFilter > -1, e => e.TopicVersionStatus == topicVersionStatusFilter)
                        .WhereIf(input.MinPublishedDtmFilter != null, e => e.PublishedDtm >= input.MinPublishedDtmFilter)
                        .WhereIf(input.MaxPublishedDtmFilter != null, e => e.PublishedDtm <= input.MaxPublishedDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AgentTopicTopicNameFilter), e => e.AgentTopicFk != null && e.AgentTopicFk.TopicName == input.AgentTopicTopicNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.PublishedUserFk != null && e.PublishedUserFk.Name == input.UserNameFilter);

        var pagedAndFilteredAgentTopicVersions = filteredAgentTopicVersions
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var agentTopicVersions = from o in pagedAndFilteredAgentTopicVersions
                                 join o1 in _lookupAgentTopicRepository.GetAll() on o.AgentTopicId equals o1.Id into j1
                                 from s1 in j1.DefaultIfEmpty()

                                 join o2 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o2.Id into j2
                                 from s2 in j2.DefaultIfEmpty()

                                 join o3 in _lookupUserRepository.GetAll() on o.PublishedUserId equals o3.Id into j3
                                 from s3 in j3.DefaultIfEmpty()

                                 select new
                                 {

                                     o.Version,
                                     o.FlowDefinition,
                                     o.TopicVersionStatus,
                                     o.PublishedDtm,
                                     Id = o.Id,
                                     AgentTopicTopicName = s1 == null || s1.TopicName == null ? "" : s1.TopicName.ToString(),
                                     DatasetName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                                     UserName = s3 == null || s3.Name == null ? "" : s3.Name.ToString()
                                 };

        var totalCount = await filteredAgentTopicVersions.CountAsync();

        var dbList = await agentTopicVersions.ToListAsync();
        var results = new List<GetAgentTopicVersionForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetAgentTopicVersionForViewDto()
            {
                AgentTopicVersion = new AgentTopicVersionDto
                {

                    Version = o.Version,
                    FlowDefinition = o.FlowDefinition,
                    TopicVersionStatus = o.TopicVersionStatus,
                    PublishedDtm = o.PublishedDtm,
                    Id = o.Id,
                },
                AgentTopicTopicName = o.AgentTopicTopicName,
                DatasetName = o.DatasetName,
                UserName = o.UserName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetAgentTopicVersionForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetAgentTopicVersionForViewDto> GetAgentTopicVersionForView(EntityDto<Guid> input)
    {
        var agentTopicVersion = await _agentTopicVersionRepository.GetAsync(input.Id);

        var output = new GetAgentTopicVersionForViewDto { AgentTopicVersion = ObjectMapper.Map<AgentTopicVersionDto>(agentTopicVersion) };

        if (output.AgentTopicVersion.AgentTopicId != null)
        {
            var _lookupAgentTopic = await _lookupAgentTopicRepository.FirstOrDefaultAsync((Guid)output.AgentTopicVersion.AgentTopicId);
            output.AgentTopicTopicName = _lookupAgentTopic?.TopicName.ToString();
        }

        if (output.AgentTopicVersion.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.AgentTopicVersion.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        if (output.AgentTopicVersion.PublishedUserId != null)
        {
            var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.AgentTopicVersion.PublishedUserId);
            output.UserName = _lookupUser?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions_Edit)]
    public virtual async Task<GetAgentTopicVersionForEditOutput> GetAgentTopicVersionForEdit(EntityDto<Guid> input)
    {
        var agentTopicVersion = await _agentTopicVersionRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetAgentTopicVersionForEditOutput { AgentTopicVersion = ObjectMapper.Map<CreateOrEditAgentTopicVersionDto>(agentTopicVersion) };

        if (output.AgentTopicVersion.AgentTopicId != null)
        {
            var _lookupAgentTopic = await _lookupAgentTopicRepository.FirstOrDefaultAsync((Guid)output.AgentTopicVersion.AgentTopicId);
            output.AgentTopicTopicName = _lookupAgentTopic?.TopicName.ToString();
        }

        if (output.AgentTopicVersion.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.AgentTopicVersion.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        if (output.AgentTopicVersion.PublishedUserId != null)
        {
            var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.AgentTopicVersion.PublishedUserId);
            output.UserName = _lookupUser?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditAgentTopicVersionDto input)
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

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions_Create)]
    protected virtual async Task Create(CreateOrEditAgentTopicVersionDto input)
    {
        var agentTopicVersion = ObjectMapper.Map<AgentTopicVersion>(input);

        if (AbpSession.TenantId != null)
        {
            agentTopicVersion.TenantId = (int?)AbpSession.TenantId;
        }

        await _agentTopicVersionRepository.InsertAsync(agentTopicVersion);

    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions_Edit)]
    protected virtual async Task Update(CreateOrEditAgentTopicVersionDto input)
    {
        var agentTopicVersion = await _agentTopicVersionRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, agentTopicVersion);

    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _agentTopicVersionRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions)]
    public async Task<PagedResultDto<AgentTopicVersionAgentTopicLookupTableDto>> GetAllAgentTopicForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupAgentTopicRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.TopicName != null && e.TopicName.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var agentTopicList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<AgentTopicVersionAgentTopicLookupTableDto>();
        foreach (var agentTopic in agentTopicList)
        {
            lookupTableDtoList.Add(new AgentTopicVersionAgentTopicLookupTableDto
            {
                Id = agentTopic.Id.ToString(),
                DisplayName = agentTopic.TopicName.ToString()
            });
        }

        return new PagedResultDto<AgentTopicVersionAgentTopicLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions)]
    public async Task<PagedResultDto<AgentTopicVersionDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupDatasetRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<AgentTopicVersionDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new AgentTopicVersionDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<AgentTopicVersionDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_AgentTopicVersions)]
    public async Task<PagedResultDto<AgentTopicVersionUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupUserRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var userList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<AgentTopicVersionUserLookupTableDto>();
        foreach (var user in userList)
        {
            lookupTableDtoList.Add(new AgentTopicVersionUserLookupTableDto
            {
                Id = user.Id,
                DisplayName = user.Name.ToString()
            });
        }

        return new PagedResultDto<AgentTopicVersionUserLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}