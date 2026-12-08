using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface ICampaignAudiencesAppService : IApplicationService 
{
    Task<PagedResultDto<GetCampaignAudienceForViewDto>> GetAll(GetAllCampaignAudiencesInput input);

        Task<GetCampaignAudienceForViewDto> GetCampaignAudienceForView(EntityDto<Guid> input);

    Task<GetCampaignAudienceForEditOutput> GetCampaignAudienceForEdit(EntityDto<Guid> input);
    
    Task<List<string>> GetCampaignAudienceExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditCampaignAudienceDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    Task<FileDto> GetCampaignAudiencesToExcel(GetAllCampaignAudiencesForExcelInput input);

		
    
    
		Task<PagedResultDto<CampaignAudienceContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignAudienceCampaignLookupTableDto>> GetAllCampaignForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<CampaignAudienceUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<CampaignAudienceContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input);
		
		Task<CampaignAudienceCampaignLookupTableDto> CreateCampaignForLookup(CreateCampaignForLookupInput input);
		
    
    

    
}
