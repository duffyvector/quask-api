using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IMessagingEndpointsAppService : IApplicationService
{
    Task<PagedResultDto<GetMessagingEndpointForViewDto>> GetAll(GetAllMessagingEndpointsInput input);

    Task<GetMessagingEndpointForEditOutput> GetMessagingEndpointForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditMessagingEndpointDto input);

    Task Delete(EntityDto<Guid> input);

}