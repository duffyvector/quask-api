using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IGroupMembersAppService : IApplicationService 
{
    Task<PagedResultDto<GetGroupMemberForViewDto>> GetAll(GetAllGroupMembersInput input);

        Task<GetGroupMemberForViewDto> GetGroupMemberForView(EntityDto<Guid> input);

    Task<GetGroupMemberForEditOutput> GetGroupMemberForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditGroupMemberDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
		Task<PagedResultDto<GroupMemberUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<GroupMemberGroupLookupTableDto>> GetAllGroupForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<GroupMemberGroupLookupTableDto> CreateGroupForLookup(CreateGroupForLookupInput input);
		
    
    

    
}
