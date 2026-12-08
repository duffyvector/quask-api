using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface ICampaignActionsAppService : IApplicationService 
{
    Task<PagedResultDto<GetCampaignActionForViewDto>> GetAll(GetAllCampaignActionsInput input);

        Task<GetCampaignActionForViewDto> GetCampaignActionForView(EntityDto<Guid> input);

    Task<GetCampaignActionForEditOutput> GetCampaignActionForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditCampaignActionDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
		Task<PagedResultDto<CampaignActionHTMLTemplateLookupTableDto>> GetAllHTMLTemplateForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignActionMessageTemplateLookupTableDto>> GetAllMessageTemplateForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignActionUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignActionCampaignLookupTableDto>> GetAllCampaignForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignActionGroupLookupTableDto>> GetAllGroupForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<CampaignActionHTMLTemplateLookupTableDto> CreateHTMLTemplateForLookup(CreateHTMLTemplateForLookupInput input);
		
		Task<CampaignActionMessageTemplateLookupTableDto> CreateMessageTemplateForLookup(CreateMessageTemplateForLookupInput input);
		
		Task<CampaignActionCampaignLookupTableDto> CreateCampaignForLookup(CreateCampaignForLookupInput input);
		
        Task<CampaignActionGroupLookupTableDto> CreateGroupForLookup(vectorapp.Configuration.Dtos.CreateGroupForLookupInput input);
		
    
    

    
}
