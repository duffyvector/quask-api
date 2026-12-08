using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface ICampaignSubscribersAppService : IApplicationService 
{
    Task<PagedResultDto<GetCampaignSubscriberForViewDto>> GetAll(GetAllCampaignSubscribersInput input);

        Task<GetCampaignSubscriberForViewDto> GetCampaignSubscriberForView(EntityDto<Guid> input);

    Task<GetCampaignSubscriberForEditOutput> GetCampaignSubscriberForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditCampaignSubscriberDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
		Task<PagedResultDto<CampaignSubscriberContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignSubscriberUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<CampaignSubscriberContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input);
		
    
    

    
}
