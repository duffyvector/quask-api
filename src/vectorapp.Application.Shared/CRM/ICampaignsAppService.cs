using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface ICampaignsAppService : IApplicationService 
{
    Task<PagedResultDto<GetCampaignForViewDto>> GetAll(GetAllCampaignsInput input);

        Task<GetCampaignForViewDto> GetCampaignForView(EntityDto<Guid> input);

    Task<GetCampaignForEditOutput> GetCampaignForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditCampaignDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
    
    
    
    

    
}
