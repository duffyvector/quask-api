using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IAgentTopicVersionsAppService : IApplicationService
{
    Task<PagedResultDto<GetAgentTopicVersionForViewDto>> GetAll(GetAllAgentTopicVersionsInput input);

    Task<GetAgentTopicVersionForViewDto> GetAgentTopicVersionForView(EntityDto<Guid> input);

    Task<GetAgentTopicVersionForEditOutput> GetAgentTopicVersionForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditAgentTopicVersionDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<AgentTopicVersionAgentTopicLookupTableDto>> GetAllAgentTopicForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<AgentTopicVersionDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<AgentTopicVersionUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);

}