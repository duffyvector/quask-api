using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IGroupsAppService : IApplicationService 
{
    Task<PagedResultDto<GetGroupForViewDto>> GetAll(GetAllGroupsInput input);

        Task<GetGroupForViewDto> GetGroupForView(EntityDto<Guid> input);

    Task<GetGroupForEditOutput> GetGroupForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditGroupDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
    
    
    
    

    
}
