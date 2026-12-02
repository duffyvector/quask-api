using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IAgentTopicsAppService : IApplicationService
{
    Task<PagedResultDto<GetAgentTopicForViewDto>> GetAll(GetAllAgentTopicsInput input);

    Task<GetAgentTopicForViewDto> GetAgentTopicForView(EntityDto<Guid> input);

    Task<GetAgentTopicForEditOutput> GetAgentTopicForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditAgentTopicDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<AgentTopicDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input);

}