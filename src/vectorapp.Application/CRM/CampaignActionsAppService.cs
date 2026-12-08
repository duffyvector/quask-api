using vectorapp.Configuration;
using vectorapp.Configuration;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;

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

[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions)]
public class CampaignActionsAppService(
					
                IRepository<CampaignAction, Guid> campaignActionRepository
            
					
					
						, IRepository<HTMLTemplate,Guid> lookupHTMLTemplateRepository
					
						, IRepository<MessageTemplate,Guid> lookupMessageTemplateRepository
					
						, IRepository<User,long> lookupUserRepository
					
						, IRepository<Campaign,Guid> lookupCampaignRepository
					
						, IRepository<Group,Guid> lookupGroupRepository
					
					
                )
             : vectorappAppServiceBase, ICampaignActionsAppService
{
     
				private readonly IRepository<CampaignAction, Guid> _campaignActionRepository = campaignActionRepository;

				
				
						private readonly IRepository<HTMLTemplate,Guid> _lookupHTMLTemplateRepository = lookupHTMLTemplateRepository;
					
						private readonly IRepository<MessageTemplate,Guid> _lookupMessageTemplateRepository = lookupMessageTemplateRepository;
					
						private readonly IRepository<User,long> _lookupUserRepository = lookupUserRepository;
					
						private readonly IRepository<Campaign,Guid> _lookupCampaignRepository = lookupCampaignRepository;
					
						private readonly IRepository<Group,Guid> _lookupGroupRepository = lookupGroupRepository;
					
				
            

     public virtual async Task<PagedResultDto<GetCampaignActionForViewDto>> GetAll(GetAllCampaignActionsInput input)
     {
        var filteredCampaignActions = ApplyFilters(_campaignActionRepository.GetAll()
						.Include( e => e.EmailTemplateFk)
						.Include( e => e.MessageTemplateFk)
						.Include( e => e.TaskUserFk)
						.Include( e => e.CampaignFk)
						.Include( e => e.MoveToCampaignFk)
						.Include( e => e.GroupFk), input);

        var campaignActions = from o in filteredCampaignActions
                         join o1 in _lookupHTMLTemplateRepository.GetAll() on o.EmailTemplateId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupMessageTemplateRepository.GetAll() on o.MessageTemplateId equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupUserRepository.GetAll() on o.TaskUserId equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
                         join o4 in _lookupCampaignRepository.GetAll() on o.CampaignId equals o4.Id into j4
                         from s4 in j4.DefaultIfEmpty()
                         
                         join o5 in _lookupCampaignRepository.GetAll() on o.MoveToCampaignId equals o5.Id into j5
                         from s5 in j5.DefaultIfEmpty()
                         
                         join o6 in _lookupGroupRepository.GetAll() on o.GroupId equals o6.Id into j6
                         from s6 in j6.DefaultIfEmpty()
                         
            select new
            {
              
                                o.Description,
                                o.ActionType,
                                o.Day,
                                o.Time,
              Id = o.Id,
                         	HTMLTemplateName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                         	MessageTemplateName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                         	UserName = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                         	CampaignName = s4 == null || s4.Name == null ? "" : s4.Name.ToString(),
                         	CampaignName1 = s5 == null || s5.Name == null ? "" : s5.Name.ToString(),
                         	GroupName = s6 == null || s6.Name == null ? "" : s6.Name.ToString()
            };

        var pagedAndFilteredCampaignActions = campaignActions
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredCampaignActions.CountAsync();

        var dbList = await pagedAndFilteredCampaignActions.ToListAsync();
        var results = new List<GetCampaignActionForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetCampaignActionForViewDto()
            {
                CampaignAction = new CampaignActionDto
                {
                   
                                Description = o.Description,
                                ActionType = o.ActionType,
                                Day = o.Day,
                                Time = o.Time,
                    Id = o.Id,
                },
                         	HTMLTemplateName = o.HTMLTemplateName,
                         	MessageTemplateName = o.MessageTemplateName,
                         	UserName = o.UserName,
                         	CampaignName = o.CampaignName,
                         	CampaignName1 = o.CampaignName1,
                         	GroupName = o.GroupName
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetCampaignActionForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetCampaignActionForViewDto> GetCampaignActionForView(EntityDto<Guid> input)
         {
            var campaignAction = await _campaignActionRepository.GetAsync(input.Id);

            var output = new GetCampaignActionForViewDto { CampaignAction = ObjectMapper.Map<CampaignActionDto>(campaignAction) };
			
							if (output.CampaignAction.EmailTemplateId != null)
							{
								var _lookupHTMLTemplate = await _lookupHTMLTemplateRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.EmailTemplateId);
								output.HTMLTemplateName = _lookupHTMLTemplate?.Name.ToString();
							}
						
							if (output.CampaignAction.MessageTemplateId != null)
							{
								var _lookupMessageTemplate = await _lookupMessageTemplateRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.MessageTemplateId);
								output.MessageTemplateName = _lookupMessageTemplate?.Name.ToString();
							}
						
							if (output.CampaignAction.TaskUserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.CampaignAction.TaskUserId);
								output.UserName = _lookupUser?.Name.ToString();
							}
						
							if (output.CampaignAction.CampaignId != null)
							{
								var _lookupCampaign = await _lookupCampaignRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.CampaignId);
								output.CampaignName = _lookupCampaign?.Name.ToString();
							}
						
							if (output.CampaignAction.MoveToCampaignId != null)
							{
								var _lookupCampaign = await _lookupCampaignRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.MoveToCampaignId);
								output.CampaignName1 = _lookupCampaign?.Name.ToString();
							}
						
							if (output.CampaignAction.GroupId != null)
							{
								var _lookupGroup = await _lookupGroupRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.GroupId);
								output.GroupName = _lookupGroup?.Name.ToString();
							}
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Edit)]
     public virtual async Task<GetCampaignActionForEditOutput> GetCampaignActionForEdit(EntityDto<Guid> input)
     {
        var campaignAction = await _campaignActionRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetCampaignActionForEditOutput {CampaignAction = ObjectMapper.Map<CreateOrEditCampaignActionDto>(campaignAction)};
        
        
							if (output.CampaignAction.EmailTemplateId != null)
							{
								var _lookupHTMLTemplate = await _lookupHTMLTemplateRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.EmailTemplateId);
								output.HTMLTemplateName = _lookupHTMLTemplate?.Name.ToString();
							}
						
							if (output.CampaignAction.MessageTemplateId != null)
							{
								var _lookupMessageTemplate = await _lookupMessageTemplateRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.MessageTemplateId);
								output.MessageTemplateName = _lookupMessageTemplate?.Name.ToString();
							}
						
							if (output.CampaignAction.TaskUserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.CampaignAction.TaskUserId);
								output.UserName = _lookupUser?.Name.ToString();
							}
						
							if (output.CampaignAction.CampaignId != null)
							{
								var _lookupCampaign = await _lookupCampaignRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.CampaignId);
								output.CampaignName = _lookupCampaign?.Name.ToString();
							}
						
							if (output.CampaignAction.MoveToCampaignId != null)
							{
								var _lookupCampaign = await _lookupCampaignRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.MoveToCampaignId);
								output.CampaignName1 = _lookupCampaign?.Name.ToString();
							}
						
							if (output.CampaignAction.GroupId != null)
							{
								var _lookupGroup = await _lookupGroupRepository.FirstOrDefaultAsync((Guid)output.CampaignAction.GroupId);
								output.GroupName = _lookupGroup?.Name.ToString();
							}
						
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditCampaignActionDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Create)]
     protected virtual async Task Create(CreateOrEditCampaignActionDto input)
     {
        var campaignAction = ObjectMapper.Map<CampaignAction>(input);

        
			if (AbpSession.TenantId != null)
			{
				campaignAction.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _campaignActionRepository.InsertAsync(campaignAction);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Edit)]
     protected virtual async Task Update(CreateOrEditCampaignActionDto input)
     {
        var campaignAction = await _campaignActionRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, campaignAction);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _campaignActionRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<CampaignAction> ApplyFilters(IQueryable<CampaignAction> query, GetAllCampaignActionsInput input)
      {
         var actionTypeFilter = input.ActionTypeFilter.HasValue
                        ? (ActionType) input.ActionTypeFilter
                        : default;			
					
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Description.Contains(input.Filter) || e.Time.Contains(input.Filter) || e.TaskSubject.Contains(input.Filter) || e.TaskDueTime.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter),  e => e.Description.Contains(input.DescriptionFilter))
						.WhereIf(input.ActionTypeFilter.HasValue && input.ActionTypeFilter > -1, e => e.ActionType == actionTypeFilter)
						.WhereIf(input.MinDayFilter != null, e => e.Day >= input.MinDayFilter)
						.WhereIf(input.MaxDayFilter != null, e => e.Day <= input.MaxDayFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.TimeFilter),  e => e.Time.Contains(input.TimeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.HTMLTemplateNameFilter), e => e.EmailTemplateFk != null && e.EmailTemplateFk.Name == input.HTMLTemplateNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.MessageTemplateNameFilter), e => e.MessageTemplateFk != null && e.MessageTemplateFk.Name == input.MessageTemplateNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.TaskUserFk != null && e.TaskUserFk.Name == input.UserNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CampaignNameFilter), e => e.CampaignFk != null && e.CampaignFk.Name == input.CampaignNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CampaignName1Filter), e => e.MoveToCampaignFk != null && e.MoveToCampaignFk.Name == input.CampaignName1Filter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.GroupNameFilter), e => e.GroupFk != null && e.GroupFk.Name == input.GroupNameFilter);
      }
       

       

      

      

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions)]
         public async Task<PagedResultDto<CampaignActionHTMLTemplateLookupTableDto>> GetAllHTMLTemplateForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupHTMLTemplateRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var htmlTemplateList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignActionHTMLTemplateLookupTableDto>();
			foreach(var htmlTemplate in htmlTemplateList){
				lookupTableDtoList.Add(new CampaignActionHTMLTemplateLookupTableDto
				{
					Id = htmlTemplate.Id.ToString(),
					DisplayName =  htmlTemplate.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignActionHTMLTemplateLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions)]
         public async Task<PagedResultDto<CampaignActionMessageTemplateLookupTableDto>> GetAllMessageTemplateForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupMessageTemplateRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var messageTemplateList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignActionMessageTemplateLookupTableDto>();
			foreach(var messageTemplate in messageTemplateList){
				lookupTableDtoList.Add(new CampaignActionMessageTemplateLookupTableDto
				{
					Id = messageTemplate.Id.ToString(),
					DisplayName =  messageTemplate.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignActionMessageTemplateLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions)]
         public async Task<PagedResultDto<CampaignActionUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupUserRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var userList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignActionUserLookupTableDto>();
			foreach(var user in userList){
				lookupTableDtoList.Add(new CampaignActionUserLookupTableDto
				{
					Id = user.Id,
					DisplayName =  user.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignActionUserLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions)]
         public async Task<PagedResultDto<CampaignActionCampaignLookupTableDto>> GetAllCampaignForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupCampaignRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var campaignList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignActionCampaignLookupTableDto>();
			foreach(var campaign in campaignList){
				lookupTableDtoList.Add(new CampaignActionCampaignLookupTableDto
				{
					Id = campaign.Id.ToString(),
					DisplayName =  campaign.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignActionCampaignLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions)]
         public async Task<PagedResultDto<CampaignActionGroupLookupTableDto>> GetAllGroupForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupGroupRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var groupList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<CampaignActionGroupLookupTableDto>();
			foreach(var group in groupList){
				lookupTableDtoList.Add(new CampaignActionGroupLookupTableDto
				{
					Id = group.Id.ToString(),
					DisplayName =  group.Name.ToString()
				});
			}

            return new PagedResultDto<CampaignActionGroupLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

      

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Create)]
         public async Task<CampaignActionHTMLTemplateLookupTableDto> CreateHTMLTemplateForLookup(CreateHTMLTemplateForLookupInput input)
         {
            var htmlTemplate = ObjectMapper.Map<HTMLTemplate>(input);

            await _lookupHTMLTemplateRepository.InsertAsync(htmlTemplate);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignActionHTMLTemplateLookupTableDto
            {
                Id = htmlTemplate.Id.ToString(),
                DisplayName = htmlTemplate.Name.ToString()
            };
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Create)]
         public async Task<CampaignActionMessageTemplateLookupTableDto> CreateMessageTemplateForLookup(CreateMessageTemplateForLookupInput input)
         {
            var messageTemplate = ObjectMapper.Map<MessageTemplate>(input);

            await _lookupMessageTemplateRepository.InsertAsync(messageTemplate);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignActionMessageTemplateLookupTableDto
            {
                Id = messageTemplate.Id.ToString(),
                DisplayName = messageTemplate.Name.ToString()
            };
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Create)]
         public async Task<CampaignActionCampaignLookupTableDto> CreateCampaignForLookup(CreateCampaignForLookupInput input)
         {
            var campaign = ObjectMapper.Map<Campaign>(input);

            await _lookupCampaignRepository.InsertAsync(campaign);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignActionCampaignLookupTableDto
            {
                Id = campaign.Id.ToString(),
                DisplayName = campaign.Name.ToString()
            };
         }

        [AbpAuthorize(AppPermissions.Pages_Administration_CampaignActions_Create)]
         public async Task<CampaignActionGroupLookupTableDto> CreateGroupForLookup(vectorapp.Configuration.Dtos.CreateGroupForLookupInput input)
         {
            var group = ObjectMapper.Map<Group>(input);

            await _lookupGroupRepository.InsertAsync(group);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new CampaignActionGroupLookupTableDto
            {
                Id = group.Id.ToString(),
                DisplayName = group.Name.ToString()
            };
         }

      

     
     
     

     
}
