using vectorapp.Authorization.Users;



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

[AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers)]
public class CampaignSubscribersAppService(
					
                IRepository<CampaignSubscriber, Guid> campaignSubscriberRepository
            
					
					
						, IRepository<Contact,Guid> lookupContactRepository
					
						, IRepository<User,long> lookupUserRepository
					
					
                )
             : vectorappAppServiceBase, ICampaignSubscribersAppService
{
     
				private readonly IRepository<CampaignSubscriber, Guid> _campaignSubscriberRepository = campaignSubscriberRepository;

				
				
						private readonly IRepository<Contact,Guid> _lookupContactRepository = lookupContactRepository;
					
						private readonly IRepository<User,long> _lookupUserRepository = lookupUserRepository;
					
				
            

     public virtual async Task<PagedResultDto<GetCampaignSubscriberForViewDto>> GetAll(GetAllCampaignSubscribersInput input)
     {
        var filteredCampaignSubscribers = ApplyFilters(_campaignSubscriberRepository.GetAll()
						.Include( e => e.ContactFk)
						.Include( e => e.SubscriberUserFk), input);

        var campaignSubscribers = from o in filteredCampaignSubscribers
                         join o1 in _lookupContactRepository.GetAll() on o.ContactId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupUserRepository.GetAll() on o.SubscriberUserId equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
            select new
            {
              
              Id = o.Id,
                         	ContactFirstName = s1 == null || s1.FirstName == null ? "" : s1.FirstName.ToString(),
                         	UserName = s2 == null || s2.Name == null ? "" : s2.Name.ToString()
            };

        var pagedAndFilteredCampaignSubscribers = campaignSubscribers
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredCampaignSubscribers.CountAsync();

        var dbList = await pagedAndFilteredCampaignSubscribers.ToListAsync();
        var results = new List<GetCampaignSubscriberForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetCampaignSubscriberForViewDto()
            {
                CampaignSubscriber = new CampaignSubscriberDto
                {
                   
                    Id = o.Id,
                },
                         	ContactFirstName = o.ContactFirstName,
                         	UserName = o.UserName
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetCampaignSubscriberForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetCampaignSubscriberForViewDto> GetCampaignSubscriberForView(EntityDto<Guid> input)
         {
            var campaignSubscriber = await _campaignSubscriberRepository.GetAsync(input.Id);

            var output = new GetCampaignSubscriberForViewDto { CampaignSubscriber = ObjectMapper.Map<CampaignSubscriberDto>(campaignSubscriber) };
			
							if (output.CampaignSubscriber.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.CampaignSubscriber.ContactId);
								output.ContactFirstName = _lookupContact?.FirstName.ToString();
							}
						
							if (output.CampaignSubscriber.SubscriberUserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.CampaignSubscriber.SubscriberUserId);
								output.UserName = _lookupUser?.Name.ToString();
							}
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers_Edit)]
     public virtual async Task<GetCampaignSubscriberForEditOutput> GetCampaignSubscriberForEdit(EntityDto<Guid> input)
     {
        var campaignSubscriber = await _campaignSubscriberRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetCampaignSubscriberForEditOutput {CampaignSubscriber = ObjectMapper.Map<CreateOrEditCampaignSubscriberDto>(campaignSubscriber)};
        
        
							if (output.CampaignSubscriber.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.CampaignSubscriber.ContactId);
								output.ContactFirstName = _lookupContact?.FirstName.ToString();
							}
						
							if (output.CampaignSubscriber.SubscriberUserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.CampaignSubscriber.SubscriberUserId);
								output.UserName = _lookupUser?.Name.ToString();
							}
						
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditCampaignSubscriberDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers_Create)]
     protected virtual async Task Create(CreateOrEditCampaignSubscriberDto input)
     {
        var campaignSubscriber = ObjectMapper.Map<CampaignSubscriber>(input);

        
			if (AbpSession.TenantId != null)
			{
				campaignSubscriber.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _campaignSubscriberRepository.InsertAsync(campaignSubscriber);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers_Edit)]
     protected virtual async Task Update(CreateOrEditCampaignSubscriberDto input)
     {
        var campaignSubscriber = await _campaignSubscriberRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, campaignSubscriber);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _campaignSubscriberRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<CampaignSubscriber> ApplyFilters(IQueryable<CampaignSubscriber> query, GetAllCampaignSubscribersInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false )
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContactFirstNameFilter), e => e.ContactFk != null && e.ContactFk.FirstName == input.ContactFirstNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.SubscriberUserFk != null && e.SubscriberUserFk.Name == input.UserNameFilter);
      }
       

       

      

      

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers)]
         public async Task<PagedResultDto<CampaignSubscriberContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupContactRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.FirstName != null && e.FirstName.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var contactList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignSubscriberContactLookupTableDto>();
			foreach(var contact in contactList){
				lookupTableDtoList.Add(new CampaignSubscriberContactLookupTableDto
				{
					Id = contact.Id.ToString(),
					DisplayName =  contact.FirstName.ToString()
				});
			}

            return new PagedResultDto<CampaignSubscriberContactLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers)]
         public async Task<PagedResultDto<CampaignSubscriberUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupUserRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var userList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignSubscriberUserLookupTableDto>();
			foreach(var user in userList){
				lookupTableDtoList.Add(new CampaignSubscriberUserLookupTableDto
				{
					Id = user.Id,
					DisplayName =  user.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignSubscriberUserLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

      

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignSubscribers_Create)]
         public async Task<CampaignSubscriberContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input)
         {
            var contact = ObjectMapper.Map<Contact>(input);

            await _lookupContactRepository.InsertAsync(contact);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignSubscriberContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = contact.FirstName.ToString()
            };
         }

      

     
     
     

     
}
