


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

[AbpAuthorize(AppPermissions.Pages_Administration_OpportunitySources)]
public class OpportunitySourcesAppService(
					
                IRepository<OpportunitySource, Guid> opportunitySourceRepository
            
					
					
					
                )
             : vectorappAppServiceBase, IOpportunitySourcesAppService
{
     
				private readonly IRepository<OpportunitySource, Guid> _opportunitySourceRepository = opportunitySourceRepository;

				
				
				
            

     public virtual async Task<PagedResultDto<GetOpportunitySourceForViewDto>> GetAll(GetAllOpportunitySourcesInput input)
     {
        var filteredOpportunitySources = ApplyFilters(_opportunitySourceRepository.GetAll(), input);

        var opportunitySources = from o in filteredOpportunitySources
            select new
            {
              
                                o.Name,
                                o.StartDtm,
                                o.EndDtm,
                                o.Category,
              Id = o.Id
            };

        var pagedAndFilteredOpportunitySources = opportunitySources
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredOpportunitySources.CountAsync();

        var dbList = await pagedAndFilteredOpportunitySources.ToListAsync();
        var results = new List<GetOpportunitySourceForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetOpportunitySourceForViewDto()
            {
                OpportunitySource = new OpportunitySourceDto
                {
                   
                                Name = o.Name,
                                StartDtm = o.StartDtm,
                                EndDtm = o.EndDtm,
                                Category = o.Category,
                    Id = o.Id,
                }
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetOpportunitySourceForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetOpportunitySourceForViewDto> GetOpportunitySourceForView(EntityDto<Guid> input)
         {
            var opportunitySource = await _opportunitySourceRepository.GetAsync(input.Id);

            var output = new GetOpportunitySourceForViewDto { OpportunitySource = ObjectMapper.Map<OpportunitySourceDto>(opportunitySource) };
			
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_OpportunitySources_Edit)]
     public virtual async Task<GetOpportunitySourceForEditOutput> GetOpportunitySourceForEdit(EntityDto<Guid> input)
     {
        var opportunitySource = await _opportunitySourceRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetOpportunitySourceForEditOutput {OpportunitySource = ObjectMapper.Map<CreateOrEditOpportunitySourceDto>(opportunitySource)};
        
        
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditOpportunitySourceDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_OpportunitySources_Create)]
     protected virtual async Task Create(CreateOrEditOpportunitySourceDto input)
     {
        var opportunitySource = ObjectMapper.Map<OpportunitySource>(input);

        
			if (AbpSession.TenantId != null)
			{
				opportunitySource.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _opportunitySourceRepository.InsertAsync(opportunitySource);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_OpportunitySources_Edit)]
     protected virtual async Task Update(CreateOrEditOpportunitySourceDto input)
     {
        var opportunitySource = await _opportunitySourceRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, opportunitySource);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_OpportunitySources_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _opportunitySourceRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<OpportunitySource> ApplyFilters(IQueryable<OpportunitySource> query, GetAllOpportunitySourcesInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.Category.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(input.MinStartDtmFilter != null, e => e.StartDtm >= input.MinStartDtmFilter)
						.WhereIf(input.MaxStartDtmFilter != null, e => e.StartDtm <= input.MaxStartDtmFilter)
						.WhereIf(input.MinEndDtmFilter != null, e => e.EndDtm >= input.MinEndDtmFilter)
						.WhereIf(input.MaxEndDtmFilter != null, e => e.EndDtm <= input.MaxEndDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CategoryFilter),  e => e.Category.Contains(input.CategoryFilter));
      }
       

       

      

      

      

      

     
     
     

     
}
