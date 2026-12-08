
using vectorapp.crm;


using System;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.crm.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Administration_Campaigns)]
public class CampaignsAppService(
					
                IRepository<Campaign, Guid> campaignRepository
            
					
					
					
                )
             : vectorappAppServiceBase, ICampaignsAppService
{
     
				private readonly IRepository<Campaign, Guid> _campaignRepository = campaignRepository;

				
				
				
            

     public virtual async Task<PagedResultDto<GetCampaignForViewDto>> GetAll(GetAllCampaignsInput input)
     {
        var filteredCampaigns = ApplyFilters(_campaignRepository.GetAll(), input);

        var campaigns = from o in filteredCampaigns
            select new
            {
              
                                o.Name,
                                o.Description,
                                o.CampaignType,
                                o.CampaignEntityType,
                                o.CampaignStatus,
              Id = o.Id
            };

        var pagedAndFilteredCampaigns = campaigns
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredCampaigns.CountAsync();

        var dbList = await pagedAndFilteredCampaigns.ToListAsync();
        var results = new List<GetCampaignForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetCampaignForViewDto()
            {
                Campaign = new CampaignDto
                {
                   
                                Name = o.Name,
                                Description = o.Description,
                                CampaignType = o.CampaignType,
                                CampaignEntityType = o.CampaignEntityType,
                                CampaignStatus = o.CampaignStatus,
                    Id = o.Id,
                }
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetCampaignForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetCampaignForViewDto> GetCampaignForView(EntityDto<Guid> input)
         {
            var campaign = await _campaignRepository.GetAsync(input.Id);

            var output = new GetCampaignForViewDto { Campaign = ObjectMapper.Map<CampaignDto>(campaign) };
			
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_Campaigns_Edit)]
     public virtual async Task<GetCampaignForEditOutput> GetCampaignForEdit(EntityDto<Guid> input)
     {
        var campaign = await _campaignRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetCampaignForEditOutput {Campaign = ObjectMapper.Map<CreateOrEditCampaignDto>(campaign)};
        
        
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditCampaignDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Campaigns_Create)]
     protected virtual async Task Create(CreateOrEditCampaignDto input)
     {
        var campaign = ObjectMapper.Map<Campaign>(input);

        
			if (AbpSession.TenantId != null)
			{
				campaign.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _campaignRepository.InsertAsync(campaign);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Campaigns_Edit)]
     protected virtual async Task Update(CreateOrEditCampaignDto input)
     {
        var campaign = await _campaignRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, campaign);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Campaigns_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _campaignRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<Campaign> ApplyFilters(IQueryable<Campaign> query, GetAllCampaignsInput input)
      {
         var campaignTypeFilter = input.CampaignTypeFilter.HasValue
                        ? (CampaignType) input.CampaignTypeFilter
                        : default;			
					var campaignEntityTypeFilter = input.CampaignEntityTypeFilter.HasValue
                        ? (CampaignEntityType) input.CampaignEntityTypeFilter
                        : default;			
					var campaignStatusFilter = input.CampaignStatusFilter.HasValue
                        ? (CampaignStatus) input.CampaignStatusFilter
                        : default;			
					
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.Description.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter),  e => e.Description.Contains(input.DescriptionFilter))
						.WhereIf(input.CampaignTypeFilter.HasValue && input.CampaignTypeFilter > -1, e => e.CampaignType == campaignTypeFilter)
						.WhereIf(input.CampaignEntityTypeFilter.HasValue && input.CampaignEntityTypeFilter > -1, e => e.CampaignEntityType == campaignEntityTypeFilter)
						.WhereIf(input.CampaignStatusFilter.HasValue && input.CampaignStatusFilter > -1, e => e.CampaignStatus == campaignStatusFilter);
      }
       

       

      

      

      

      

     
     
     

     
}
