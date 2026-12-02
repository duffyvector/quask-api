using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface IOpportunitySourcesAppService : IApplicationService 
{
    Task<PagedResultDto<GetOpportunitySourceForViewDto>> GetAll(GetAllOpportunitySourcesInput input);

        Task<GetOpportunitySourceForViewDto> GetOpportunitySourceForView(EntityDto<Guid> input);

    Task<GetOpportunitySourceForEditOutput> GetOpportunitySourceForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditOpportunitySourceDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
    
    
    
    

    
}
