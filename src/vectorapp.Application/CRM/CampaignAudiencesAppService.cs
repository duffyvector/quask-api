using vectorapp.Authorization.Users;

using vectorapp.crm;


using System;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.crm.Exporting;
using vectorapp.Exporting;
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

[AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences)]
public class CampaignAudiencesAppService(
					
                IRepository<CampaignAudience, Guid> campaignAudienceRepository
            
					, ICampaignAudiencesExcelExporter campaignAudiencesExcelExporter
					
						, IRepository<Contact,Guid> lookupContactRepository
					
						, IRepository<Campaign,Guid> lookupCampaignRepository
					
						, IRepository<User,long> lookupUserRepository
					
					
                )
             : vectorappAppServiceBase, ICampaignAudiencesAppService
{
     
				private readonly IRepository<CampaignAudience, Guid> _campaignAudienceRepository = campaignAudienceRepository;

				
				private readonly ICampaignAudiencesExcelExporter _campaignAudiencesExcelExporter = campaignAudiencesExcelExporter;
			
				
						private readonly IRepository<Contact,Guid> _lookupContactRepository = lookupContactRepository;
					
						private readonly IRepository<Campaign,Guid> _lookupCampaignRepository = lookupCampaignRepository;
					
						private readonly IRepository<User,long> _lookupUserRepository = lookupUserRepository;
					
				
            

     public virtual async Task<PagedResultDto<GetCampaignAudienceForViewDto>> GetAll(GetAllCampaignAudiencesInput input)
     {
        var filteredCampaignAudiences = ApplyFilters(_campaignAudienceRepository.GetAll()
						.Include( e => e.ContactFk)
						.Include( e => e.CampaignFk)
						.Include( e => e.AddedByUserFk), input);

        var campaignAudiences = from o in filteredCampaignAudiences
                         join o1 in _lookupContactRepository.GetAll() on o.ContactId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupCampaignRepository.GetAll() on o.CampaignId equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupUserRepository.GetAll() on o.AddedByUserId equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
            select new
            {
              
                                o.AddType,
                                o.Success,
              Id = o.Id,
                         	ContactFirstName = s1 == null || s1.FirstName == null ? "" : s1.FirstName.ToString(),
                         	CampaignName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                         	UserSurname = s3 == null || s3.Surname == null ? "" : s3.Surname.ToString()
            };

        var pagedAndFilteredCampaignAudiences = campaignAudiences
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredCampaignAudiences.CountAsync();

        var dbList = await pagedAndFilteredCampaignAudiences.ToListAsync();
        var results = new List<GetCampaignAudienceForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetCampaignAudienceForViewDto()
            {
                CampaignAudience = new CampaignAudienceDto
                {
                   
                                AddType = o.AddType,
                                Success = o.Success,
                    Id = o.Id,
                },
                         	ContactFirstName = o.ContactFirstName,
                         	CampaignName = o.CampaignName,
                         	UserSurname = o.UserSurname
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetCampaignAudienceForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetCampaignAudienceForViewDto> GetCampaignAudienceForView(EntityDto<Guid> input)
         {
            var campaignAudience = await _campaignAudienceRepository.GetAsync(input.Id);

            var output = new GetCampaignAudienceForViewDto { CampaignAudience = ObjectMapper.Map<CampaignAudienceDto>(campaignAudience) };
			
							if (output.CampaignAudience.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.CampaignAudience.ContactId);
								output.ContactFirstName = _lookupContact?.FirstName.ToString();
							}
						
							if (output.CampaignAudience.CampaignId != null)
							{
								var _lookupCampaign = await _lookupCampaignRepository.FirstOrDefaultAsync((Guid)output.CampaignAudience.CampaignId);
								output.CampaignName = _lookupCampaign?.Name.ToString();
							}
						
							if (output.CampaignAudience.AddedByUserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.CampaignAudience.AddedByUserId);
								output.UserSurname = _lookupUser?.Surname.ToString();
							}
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences_Edit)]
     public virtual async Task<GetCampaignAudienceForEditOutput> GetCampaignAudienceForEdit(EntityDto<Guid> input)
     {
        var campaignAudience = await _campaignAudienceRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetCampaignAudienceForEditOutput {CampaignAudience = ObjectMapper.Map<CreateOrEditCampaignAudienceDto>(campaignAudience)};
        
        
							if (output.CampaignAudience.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.CampaignAudience.ContactId);
								output.ContactFirstName = _lookupContact?.FirstName.ToString();
							}
						
							if (output.CampaignAudience.CampaignId != null)
							{
								var _lookupCampaign = await _lookupCampaignRepository.FirstOrDefaultAsync((Guid)output.CampaignAudience.CampaignId);
								output.CampaignName = _lookupCampaign?.Name.ToString();
							}
						
							if (output.CampaignAudience.AddedByUserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.CampaignAudience.AddedByUserId);
								output.UserSurname = _lookupUser?.Surname.ToString();
							}
						
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditCampaignAudienceDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences_Create)]
     protected virtual async Task Create(CreateOrEditCampaignAudienceDto input)
     {
        var campaignAudience = ObjectMapper.Map<CampaignAudience>(input);

        
			if (AbpSession.TenantId != null)
			{
				campaignAudience.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _campaignAudienceRepository.InsertAsync(campaignAudience);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences_Edit)]
     protected virtual async Task Update(CreateOrEditCampaignAudienceDto input)
     {
        var campaignAudience = await _campaignAudienceRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, campaignAudience);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _campaignAudienceRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<CampaignAudience> ApplyFilters(IQueryable<CampaignAudience> query, GetAllCampaignAudiencesInput input)
      {
         var addTypeFilter = input.AddTypeFilter.HasValue
                        ? (AddType) input.AddTypeFilter
                        : default;			
					
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false )
						.WhereIf(input.AddTypeFilter.HasValue && input.AddTypeFilter > -1, e => e.AddType == addTypeFilter)
						.WhereIf(input.MinExitDtmFilter != null, e => e.ExitDtm >= input.MinExitDtmFilter)
						.WhereIf(input.MaxExitDtmFilter != null, e => e.ExitDtm <= input.MaxExitDtmFilter)
						.WhereIf(input.SuccessFilter.HasValue && input.SuccessFilter > -1,  e => (input.SuccessFilter == 1 && e.Success) || (input.SuccessFilter == 0 && !e.Success) )
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContactFirstNameFilter), e => e.ContactFk != null && e.ContactFk.FirstName == input.ContactFirstNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CampaignNameFilter), e => e.CampaignFk != null && e.CampaignFk.Name == input.CampaignNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurnameFilter), e => e.AddedByUserFk != null && e.AddedByUserFk.Surname == input.UserSurnameFilter);
      }
       

       

      

		public virtual async Task<FileDto> GetCampaignAudiencesToExcel(GetAllCampaignAudiencesForExcelInput input)
         {
			var addTypeFilter = input.AddTypeFilter.HasValue
                        ? (AddType) input.AddTypeFilter
                        : default;			
					
			var filteredCampaignAudiences = (await _campaignAudienceRepository.GetAllReadonlyAsync())
						.Include( e => e.ContactFk)
						.Include( e => e.CampaignFk)
						.Include( e => e.AddedByUserFk)
						.WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false )
						.WhereIf(input.AddTypeFilter.HasValue && input.AddTypeFilter > -1, e => e.AddType == addTypeFilter)
						.WhereIf(input.MinExitDtmFilter != null, e => e.ExitDtm >= input.MinExitDtmFilter)
						.WhereIf(input.MaxExitDtmFilter != null, e => e.ExitDtm <= input.MaxExitDtmFilter)
						.WhereIf(input.SuccessFilter.HasValue && input.SuccessFilter > -1,  e => (input.SuccessFilter == 1 && e.Success) || (input.SuccessFilter == 0 && !e.Success) )
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContactFirstNameFilter), e => e.ContactFk != null && e.ContactFk.FirstName == input.ContactFirstNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CampaignNameFilter), e => e.CampaignFk != null && e.CampaignFk.Name == input.CampaignNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurnameFilter), e => e.AddedByUserFk != null && e.AddedByUserFk.Surname == input.UserSurnameFilter)
                        .WhereIf(input.ContactIdFilter.HasValue, e => e.ContactId == input.ContactIdFilter)
                        .WhereIf(input.CampaignIdFilter.HasValue, e => e.CampaignId == input.CampaignIdFilter)
                        .WhereIf(input.AddedByUserIdFilter.HasValue, e => e.AddedByUserId == input.AddedByUserIdFilter);

			var query = (from o in filteredCampaignAudiences
                         join o1 in _lookupContactRepository.GetAll() on o.ContactId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupCampaignRepository.GetAll() on o.CampaignId equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupUserRepository.GetAll() on o.AddedByUserId equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
                         select new GetCampaignAudienceForViewDto() { 
							CampaignAudience = new CampaignAudienceDto
							{
                                AddType = o.AddType,
                                Success = o.Success,
                                ContactId = o.ContactId,
                                CampaignId = o.CampaignId,
                                AddedByUserId = o.AddedByUserId,
                                Id = o.Id
							},
                         	ContactFirstName = s1 == null || s1.FirstName == null ? "" : s1.FirstName.ToString(),
                         	CampaignName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                         	UserSurname = s3 == null || s3.Surname == null ? "" : s3.Surname.ToString()
						 });

            var campaignAudienceListDtos = await query.ToListAsync();

            return await _campaignAudiencesExcelExporter.ExportToFile(campaignAudienceListDtos, input.SelectedColumns);
         }



      

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences)]
         public async Task<PagedResultDto<CampaignAudienceContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupContactRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.FirstName != null && e.FirstName.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var contactList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignAudienceContactLookupTableDto>();
			foreach(var contact in contactList){
				lookupTableDtoList.Add(new CampaignAudienceContactLookupTableDto
				{
					Id = contact.Id.ToString(),
					DisplayName =  contact.FirstName.ToString()
				});
			}

            return new PagedResultDto<CampaignAudienceContactLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences)]
         public async Task<PagedResultDto<CampaignAudienceCampaignLookupTableDto>> GetAllCampaignForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupCampaignRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var campaignList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignAudienceCampaignLookupTableDto>();
			foreach(var campaign in campaignList){
				lookupTableDtoList.Add(new CampaignAudienceCampaignLookupTableDto
				{
					Id = campaign.Id.ToString(),
					DisplayName =  campaign.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignAudienceCampaignLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences)]
         public async Task<PagedResultDto<CampaignAudienceUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupUserRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Surname != null && e.Surname.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var userList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignAudienceUserLookupTableDto>();
			foreach(var user in userList){
				lookupTableDtoList.Add(new CampaignAudienceUserLookupTableDto
				{
					Id = user.Id,
					DisplayName =  user.Surname.ToString()
				});
			}

            return new PagedResultDto<CampaignAudienceUserLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

      

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences_Create)]
         public async Task<CampaignAudienceContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input)
         {
            var contact = ObjectMapper.Map<Contact>(input);

            await _lookupContactRepository.InsertAsync(contact);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignAudienceContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = contact.FirstName.ToString()
            };
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignAudiences_Create)]
         public async Task<CampaignAudienceCampaignLookupTableDto> CreateCampaignForLookup(CreateCampaignForLookupInput input)
         {
            var campaign = ObjectMapper.Map<Campaign>(input);

            await _lookupCampaignRepository.InsertAsync(campaign);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignAudienceCampaignLookupTableDto
            {
                Id = campaign.Id.ToString(),
                DisplayName = campaign.Name.ToString()
            };
         }

      

     
     
     
              public async Task<List<string>> GetCampaignAudienceExcelColumnsToExcel()
                    {
                        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<CampaignAudienceDto>());
                    }
            

     
}
