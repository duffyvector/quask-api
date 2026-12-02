using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.UI;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Authorization.Users;
using vectorapp.crm.Dtos;
using vectorapp.crm.Exporting;
using vectorapp.Dto;
using vectorapp.Exporting;
using vectorapp.Product;
using vectorapp.Storage;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Opportunities)]
public class OpportunitiesAppService(
					
                IRepository<Opportunity, Guid> opportunityRepository
            
					, IOpportunitiesExcelExporter opportunitiesExcelExporter
					
						, IRepository<ProductCategory,long> lookupProductCategoryRepository
					
						, IRepository<User,long> lookupUserRepository
					
						, IRepository<OpportunitySource,Guid> lookupOpportunitySourceRepository
						, IRepository<Contact,Guid> lookupContactRepository
                    , RecentItemsAppService recentItemsAppService
					
					
                )
             : vectorappAppServiceBase, IOpportunitiesAppService
{
     
				private readonly IRepository<Opportunity, Guid> _opportunityRepository = opportunityRepository;

				
				private readonly IOpportunitiesExcelExporter _opportunitiesExcelExporter = opportunitiesExcelExporter;
			
				
						private readonly IRepository<ProductCategory,long> _lookupProductCategoryRepository = lookupProductCategoryRepository;
					
						private readonly IRepository<User,long> _lookupUserRepository = lookupUserRepository;

    private readonly IRepository<OpportunitySource, Guid> _lookupOpportunitySourceRepository = lookupOpportunitySourceRepository;



    private readonly IRepository<Contact, Guid> _lookupContactRepository = lookupContactRepository;

    private readonly RecentItemsAppService _recentItemsAppService = recentItemsAppService;

    public virtual async Task<PagedResultDto<GetOpportunityForViewDto>> GetAll(GetAllOpportunitiesInput input)
     {
        var filteredOpportunities = ApplyFilters(_opportunityRepository.GetAll()
						.Include( e => e.ProductCategory1Fk)
						.Include( e => e.ProductCategory2Fk)
						.Include( e => e.ProductCategory3Fk)
						.Include( e => e.ProductCategory4Fk)
						.Include( e => e.ProductCategory5Fk)
						.Include( e => e.TakerFk)
						.Include( e => e.OpportunitySourceFk)
						.Include( e => e.OwnerFk), input);

        var opportunities = from o in filteredOpportunities
                         join o1 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory1Id equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory2Id equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory3Id equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
                         join o4 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory4Id equals o4.Id into j4
                         from s4 in j4.DefaultIfEmpty()
                         
                         join o5 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory5Id equals o5.Id into j5
                         from s5 in j5.DefaultIfEmpty()
                         
                         join o6 in _lookupUserRepository.GetAll() on o.TakerId equals o6.Id into j6
                         from s6 in j6.DefaultIfEmpty()
                         
                         join o7 in _lookupOpportunitySourceRepository.GetAll() on o.OpportunitySourceId equals o7.Id into j7
                         from s7 in j7.DefaultIfEmpty()
                         
                         join o8 in _lookupUserRepository.GetAll() on o.OwnerId equals o8.Id into j8
                         from s8 in j8.DefaultIfEmpty()

                            join o9 in _lookupContactRepository.GetAll() on o.ContactId equals o9.Id into j9
                            from s9 in j9.DefaultIfEmpty()


                            select new
            {
              
                                o.Name,
                                o.Comments,
                                o.TakenOnDtm,
                                o.Status,
                                o.LastContactDtm,
                                o.FirstAppointmentDtm,
                                o.FirstQuoteDtm,
                                o.FirstContractDtm,
                                o.CanceledDtm,
                                o.FollowUpDtm,
                                o.Rehash,
                                o.Lost,
                                o.Channel,
                                o.Interest1,
                                o.Interest2,
                                o.Interest3,
                                o.Interest4,
                                o.Interest5,
                                o.Quantity1,
                                o.Quantity2,
                                o.Quantity3,
                                o.Quantity4,
                                o.Quantity5,
                                o.UtmCampaign,
                                o.UtmSource,
                                o.UtmMedium,
                                o.ExternalId,
                                o.LostReason,
              Id = o.Id,
                         	ProductCategoryName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                         	ProductCategoryName1 = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                         	ProductCategoryName2 = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                         	ProductCategoryName3 = s4 == null || s4.Name == null ? "" : s4.Name.ToString(),
                         	ProductCategoryName4 = s5 == null || s5.Name == null ? "" : s5.Name.ToString(),
                         	UserName = s6 == null || s6.Name == null ? "" : s6.Name.ToString(),
                         	OpportunitySourceName = s7 == null || s7.Name == null ? "" : s7.Name.ToString(),
                         	UserName1 = s8 == null || s8.Name == null ? "" : s8.Name.ToString()
            };

        var pagedAndFilteredOpportunities = opportunities
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredOpportunities.CountAsync();

        var dbList = await pagedAndFilteredOpportunities.ToListAsync();
        var results = new List<GetOpportunityForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetOpportunityForViewDto()
            {
                Opportunity = new OpportunityDto
                {
                   
                                Name = o.Name,
                                Comments = o.Comments,
                                TakenOnDtm = o.TakenOnDtm,
                                Status = o.Status,
                                LastContactDtm = o.LastContactDtm,
                                FirstAppointmentDtm = o.FirstAppointmentDtm,
                                FirstQuoteDtm = o.FirstQuoteDtm,
                                FirstContractDtm = o.FirstContractDtm,
                                CanceledDtm = o.CanceledDtm,
                                FollowUpDtm = o.FollowUpDtm,
                                Rehash = o.Rehash,
                                Lost = o.Lost,
                                Channel = o.Channel,
                                Interest1 = o.Interest1,
                                Interest2 = o.Interest2,
                                Interest3 = o.Interest3,
                                Interest4 = o.Interest4,
                                Interest5 = o.Interest5,
                                Quantity1 = o.Quantity1,
                                Quantity2 = o.Quantity2,
                                Quantity3 = o.Quantity3,
                                Quantity4 = o.Quantity4,
                                Quantity5 = o.Quantity5,
                                UtmCampaign = o.UtmCampaign,
                                UtmSource = o.UtmSource,
                                UtmMedium = o.UtmMedium,
                                ExternalId = o.ExternalId,
                                LostReason = o.LostReason,
                    Id = o.Id,
                },
                         	ProductCategoryName = o.ProductCategoryName,
                         	ProductCategoryName1 = o.ProductCategoryName1,
                         	ProductCategoryName2 = o.ProductCategoryName2,
                         	ProductCategoryName3 = o.ProductCategoryName3,
                         	ProductCategoryName4 = o.ProductCategoryName4,
                         	UserName = o.UserName,
                         	OpportunitySourceName = o.OpportunitySourceName,
                         	UserName1 = o.UserName1
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetOpportunityForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetOpportunityForViewDto> GetOpportunityForView(EntityDto<Guid> input)
         {
            var opportunity = await _opportunityRepository.GetAsync(input.Id);

            var output = new GetOpportunityForViewDto { Opportunity = ObjectMapper.Map<OpportunityDto>(opportunity) };
			
							if (output.Opportunity.ProductCategory1Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory1Id);
								output.ProductCategoryName = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory2Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory2Id);
								output.ProductCategoryName1 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory3Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory3Id);
								output.ProductCategoryName2 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory4Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory4Id);
								output.ProductCategoryName3 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory5Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory5Id);
								output.ProductCategoryName4 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.TakerId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Opportunity.TakerId);
								output.UserName = _lookupUser?.Name.ToString();
							}
						
							if (output.Opportunity.OpportunitySourceId != null)
							{
								var _lookupOpportunitySource = await _lookupOpportunitySourceRepository.FirstOrDefaultAsync((Guid)output.Opportunity.OpportunitySourceId);
								output.OpportunitySourceName = _lookupOpportunitySource?.Name.ToString();
							}
						
							if (output.Opportunity.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.Opportunity.ContactId);
								output.ContactName = _lookupContact?.LastName.ToString();
							}
						
							if (output.Opportunity.OwnerId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Opportunity.OwnerId);
								output.UserName1 = _lookupUser?.Name.ToString();
							}

            await _recentItemsAppService.RecordOpportunityRecentItem(
                output.Opportunity.Id,
                output.Opportunity.Name,
                output.Opportunity.ContactId);
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Opportunities_Edit)]
     public virtual async Task<GetOpportunityForEditOutput> GetOpportunityForEdit(EntityDto<Guid> input)
     {
        var opportunity = await _opportunityRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetOpportunityForEditOutput {Opportunity = ObjectMapper.Map<CreateOrEditOpportunityDto>(opportunity)};
        
        
							if (output.Opportunity.ProductCategory1Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory1Id);
								output.ProductCategoryName = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory2Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory2Id);
								output.ProductCategoryName1 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory3Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory3Id);
								output.ProductCategoryName2 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory4Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory4Id);
								output.ProductCategoryName3 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.ProductCategory5Id != null)
							{
								var _lookupProductCategory = await _lookupProductCategoryRepository.FirstOrDefaultAsync((long)output.Opportunity.ProductCategory5Id);
								output.ProductCategoryName4 = _lookupProductCategory?.Name.ToString();
							}
						
							if (output.Opportunity.TakerId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Opportunity.TakerId);
								output.UserName = _lookupUser?.Name.ToString();
							}
						
							if (output.Opportunity.OpportunitySourceId != null)
							{
								var _lookupOpportunitySource = await _lookupOpportunitySourceRepository.FirstOrDefaultAsync((Guid)output.Opportunity.OpportunitySourceId);
								output.OpportunitySourceName = _lookupOpportunitySource?.Name.ToString();
							}
						
							if (output.Opportunity.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.Opportunity.ContactId);
								output.ContactName = _lookupContact?.LastName.ToString();
							}
						
							if (output.Opportunity.OwnerId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Opportunity.OwnerId);
								output.UserName1 = _lookupUser?.Name.ToString();
							}

        await _recentItemsAppService.RecordOpportunityRecentItem(
           output.Opportunity.Id.GetValueOrDefault(),
           output.Opportunity.Name,
           output.Opportunity.ContactId);



        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditOpportunityDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Opportunities_Create)]
     protected virtual async Task Create(CreateOrEditOpportunityDto input)
     {
        var opportunity = ObjectMapper.Map<Opportunity>(input);

        
			if (AbpSession.TenantId != null)
			{
				opportunity.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _opportunityRepository.InsertAsync(opportunity);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Opportunities_Edit)]
     protected virtual async Task Update(CreateOrEditOpportunityDto input)
     {
        var opportunity = await _opportunityRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, opportunity);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Opportunities_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _opportunityRepository.DeleteAsync(input.Id);
      }

      public virtual async Task<List<OpportunityStatusCountDto>> GetOppStatusCounts()
      {
         var filteredOpportunities = ApplyFilters(_opportunityRepository.GetAll(), new GetAllOpportunitiesInput());

         return await filteredOpportunities
            .AsNoTracking()
            .GroupBy(o => o.Status)
            .Select(g => new OpportunityStatusCountDto
            {
               Status = g.Key,
               Cnt = g.Count()
            })
            .ToListAsync();
      }

      

      

      

      

      

      

       

      
      private IQueryable<Opportunity> ApplyFilters(IQueryable<Opportunity> query, GetAllOpportunitiesInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.Comments.Contains(input.Filter) || e.Status.Contains(input.Filter) || e.Channel.Contains(input.Filter) || e.UtmCampaign.Contains(input.Filter) || e.UtmSource.Contains(input.Filter) || e.UtmMedium.Contains(input.Filter) || e.ExternalId.Contains(input.Filter) || e.LostReason.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CommentsFilter),  e => e.Comments.Contains(input.CommentsFilter))
						.WhereIf(input.MinTakenOnDtmFilter != null, e => e.TakenOnDtm >= input.MinTakenOnDtmFilter)
						.WhereIf(input.MaxTakenOnDtmFilter != null, e => e.TakenOnDtm <= input.MaxTakenOnDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter),  e => e.Status.Contains(input.StatusFilter))
						.WhereIf(input.MinLastContactDtmFilter != null, e => e.LastContactDtm >= input.MinLastContactDtmFilter)
						.WhereIf(input.MaxLastContactDtmFilter != null, e => e.LastContactDtm <= input.MaxLastContactDtmFilter)
						.WhereIf(input.MinFirstAppointmentDtmFilter != null, e => e.FirstAppointmentDtm >= input.MinFirstAppointmentDtmFilter)
						.WhereIf(input.MaxFirstAppointmentDtmFilter != null, e => e.FirstAppointmentDtm <= input.MaxFirstAppointmentDtmFilter)
						.WhereIf(input.MinFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm >= input.MinFirstQuoteDtmFilter)
						.WhereIf(input.MaxFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm <= input.MaxFirstQuoteDtmFilter)
						.WhereIf(input.MinFirstContractDtmFilter != null, e => e.FirstContractDtm >= input.MinFirstContractDtmFilter)
						.WhereIf(input.MaxFirstContractDtmFilter != null, e => e.FirstContractDtm <= input.MaxFirstContractDtmFilter)
						.WhereIf(input.MinCanceledDtmFilter != null, e => e.CanceledDtm >= input.MinCanceledDtmFilter)
						.WhereIf(input.MaxCanceledDtmFilter != null, e => e.CanceledDtm <= input.MaxCanceledDtmFilter)
						.WhereIf(input.MinFollowUpDtmFilter != null, e => e.FollowUpDtm >= input.MinFollowUpDtmFilter)
						.WhereIf(input.MaxFollowUpDtmFilter != null, e => e.FollowUpDtm <= input.MaxFollowUpDtmFilter)
						.WhereIf(input.RehashFilter.HasValue && input.RehashFilter > -1,  e => (input.RehashFilter == 1 && e.Rehash) || (input.RehashFilter == 0 && !e.Rehash) )
						.WhereIf(input.LostFilter.HasValue && input.LostFilter > -1,  e => (input.LostFilter == 1 && e.Lost) || (input.LostFilter == 0 && !e.Lost) )
						.WhereIf(!string.IsNullOrWhiteSpace(input.ChannelFilter),  e => e.Channel.Contains(input.ChannelFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UtmCampaignFilter),  e => e.UtmCampaign.Contains(input.UtmCampaignFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UtmSourceFilter),  e => e.UtmSource.Contains(input.UtmSourceFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UtmMediumFilter),  e => e.UtmMedium.Contains(input.UtmMediumFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ExternalIdFilter),  e => e.ExternalId.Contains(input.ExternalIdFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.LostReasonFilter),  e => e.LostReason.Contains(input.LostReasonFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ProductCategoryNameFilter), e => e.ProductCategory1Fk != null && e.ProductCategory1Fk.Name == input.ProductCategoryNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ProductCategoryNameFilter), e => e.ProductCategory2Fk != null && e.ProductCategory2Fk.Name == input.ProductCategoryNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ProductCategoryNameFilter), e => e.ProductCategory3Fk != null && e.ProductCategory3Fk.Name == input.ProductCategoryNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ProductCategoryNameFilter), e => e.ProductCategory4Fk != null && e.ProductCategory4Fk.Name == input.ProductCategoryNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ProductCategoryNameFilter), e => e.ProductCategory5Fk != null && e.ProductCategory5Fk.Name == input.ProductCategoryNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.TakerFk != null && e.TakerFk.Name == input.UserNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.OpportunitySourceNameFilter), e => e.OpportunitySourceFk != null && e.OpportunitySourceFk.Name == input.OpportunitySourceNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserName1Filter), e => e.OwnerFk != null && e.OwnerFk.Name == input.UserName1Filter);
      }
       

       

      

		public virtual async Task<FileDto> GetOpportunitiesToExcel(GetAllOpportunitiesForExcelInput input)
         {
			
			var filteredOpportunities = (await _opportunityRepository.GetAllReadonlyAsync())
						.Include( e => e.ProductCategory1Fk)
						.Include( e => e.ProductCategory2Fk)
						.Include( e => e.ProductCategory3Fk)
						.Include( e => e.ProductCategory4Fk)
						.Include( e => e.ProductCategory5Fk)
						.Include( e => e.TakerFk)
						.Include( e => e.OpportunitySourceFk)
						.Include( e => e.OwnerFk)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.Comments.Contains(input.Filter) || e.Status.Contains(input.Filter) || e.Channel.Contains(input.Filter) || e.Interest1.Contains(input.Filter) || e.Interest2.Contains(input.Filter) || e.Interest3.Contains(input.Filter) || e.Interest4.Contains(input.Filter) || e.Interest5.Contains(input.Filter) || e.UtmCampaign.Contains(input.Filter) || e.UtmSource.Contains(input.Filter) || e.UtmMedium.Contains(input.Filter) || e.ExternalId.Contains(input.Filter) || e.LostReason.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CommentsFilter),  e => e.Comments.Contains(input.CommentsFilter))
						.WhereIf(input.MinTakenOnDtmFilter != null, e => e.TakenOnDtm >= input.MinTakenOnDtmFilter)
						.WhereIf(input.MaxTakenOnDtmFilter != null, e => e.TakenOnDtm <= input.MaxTakenOnDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter),  e => e.Status.Contains(input.StatusFilter))
						.WhereIf(input.MinLastContactDtmFilter != null, e => e.LastContactDtm >= input.MinLastContactDtmFilter)
						.WhereIf(input.MaxLastContactDtmFilter != null, e => e.LastContactDtm <= input.MaxLastContactDtmFilter)
						.WhereIf(input.MinFirstAppointmentDtmFilter != null, e => e.FirstAppointmentDtm >= input.MinFirstAppointmentDtmFilter)
						.WhereIf(input.MaxFirstAppointmentDtmFilter != null, e => e.FirstAppointmentDtm <= input.MaxFirstAppointmentDtmFilter)
						.WhereIf(input.MinFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm >= input.MinFirstQuoteDtmFilter)
						.WhereIf(input.MaxFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm <= input.MaxFirstQuoteDtmFilter)
						.WhereIf(input.MinFirstContractDtmFilter != null, e => e.FirstContractDtm >= input.MinFirstContractDtmFilter)
						.WhereIf(input.MaxFirstContractDtmFilter != null, e => e.FirstContractDtm <= input.MaxFirstContractDtmFilter)
						.WhereIf(input.MinCanceledDtmFilter != null, e => e.CanceledDtm >= input.MinCanceledDtmFilter)
						.WhereIf(input.MaxCanceledDtmFilter != null, e => e.CanceledDtm <= input.MaxCanceledDtmFilter)
						.WhereIf(input.MinFollowUpDtmFilter != null, e => e.FollowUpDtm >= input.MinFollowUpDtmFilter)
						.WhereIf(input.MaxFollowUpDtmFilter != null, e => e.FollowUpDtm <= input.MaxFollowUpDtmFilter)
						.WhereIf(input.RehashFilter.HasValue && input.RehashFilter > -1,  e => (input.RehashFilter == 1 && e.Rehash) || (input.RehashFilter == 0 && !e.Rehash) )
						.WhereIf(input.LostFilter.HasValue && input.LostFilter > -1,  e => (input.LostFilter == 1 && e.Lost) || (input.LostFilter == 0 && !e.Lost) )
						.WhereIf(!string.IsNullOrWhiteSpace(input.ChannelFilter),  e => e.Channel.Contains(input.ChannelFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UtmCampaignFilter),  e => e.UtmCampaign.Contains(input.UtmCampaignFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UtmSourceFilter),  e => e.UtmSource.Contains(input.UtmSourceFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UtmMediumFilter),  e => e.UtmMedium.Contains(input.UtmMediumFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ExternalIdFilter),  e => e.ExternalId.Contains(input.ExternalIdFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.LostReasonFilter),  e => e.LostReason.Contains(input.LostReasonFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ProductCategoryNameFilter), e => e.ProductCategory1Fk != null && e.ProductCategory1Fk.Name == input.ProductCategoryNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.TakerFk != null && e.TakerFk.Name == input.UserNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.OpportunitySourceNameFilter), e => e.OpportunitySourceFk != null && e.OpportunitySourceFk.Name == input.OpportunitySourceNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserName1Filter), e => e.OwnerFk != null && e.OwnerFk.Name == input.UserName1Filter)
                        .WhereIf(input.TakerIdFilter.HasValue, e => e.TakerId == input.TakerIdFilter)
                        .WhereIf(input.OpportunitySourceIdFilter.HasValue, e => e.OpportunitySourceId == input.OpportunitySourceIdFilter)
                        .WhereIf(input.ContactIdFilter.HasValue, e => e.ContactId == input.ContactIdFilter)
                        .WhereIf(input.OwnerIdFilter.HasValue, e => e.OwnerId == input.OwnerIdFilter);

			var query = (from o in filteredOpportunities
                         join o1 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory1Id equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory2Id equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory3Id equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
                         join o4 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory4Id equals o4.Id into j4
                         from s4 in j4.DefaultIfEmpty()
                         
                         join o5 in _lookupProductCategoryRepository.GetAll() on o.ProductCategory5Id equals o5.Id into j5
                         from s5 in j5.DefaultIfEmpty()
                         
                         join o6 in _lookupUserRepository.GetAll() on o.TakerId equals o6.Id into j6
                         from s6 in j6.DefaultIfEmpty()
                         
                         join o7 in _lookupOpportunitySourceRepository.GetAll() on o.OpportunitySourceId equals o7.Id into j7
                         from s7 in j7.DefaultIfEmpty()
                         
                         join o8 in _lookupUserRepository.GetAll() on o.OwnerId equals o8.Id into j8
                         from s8 in j8.DefaultIfEmpty()
                         
                         select new GetOpportunityForViewDto() { 
							Opportunity = new OpportunityDto
							{
                                Name = o.Name,
                                Comments = o.Comments,
                                TakenOnDtm = o.TakenOnDtm,
                                Status = o.Status,
                                LastContactDtm = o.LastContactDtm,
                                FirstAppointmentDtm = o.FirstAppointmentDtm,
                                FirstQuoteDtm = o.FirstQuoteDtm,
                                FirstContractDtm = o.FirstContractDtm,
                                CanceledDtm = o.CanceledDtm,
                                FollowUpDtm = o.FollowUpDtm,
                                Rehash = o.Rehash,
                                Lost = o.Lost,
                                Channel = o.Channel,
                                Interest1 = o.Interest1,
                                Interest2 = o.Interest2,
                                Interest3 = o.Interest3,
                                Interest4 = o.Interest4,
                                Interest5 = o.Interest5,
                                Quantity1 = o.Quantity1,
                                Quantity2 = o.Quantity2,
                                Quantity3 = o.Quantity3,
                                Quantity4 = o.Quantity4,
                                Quantity5 = o.Quantity5,
                                UtmCampaign = o.UtmCampaign,
                                UtmSource = o.UtmSource,
                                UtmMedium = o.UtmMedium,
                                ExternalId = o.ExternalId,
                                LostReason = o.LostReason,
                                ProductCategory1Id = o.ProductCategory1Id,
                                ProductCategory2Id = o.ProductCategory2Id,
                                ProductCategory3Id = o.ProductCategory3Id,
                                ProductCategory4Id = o.ProductCategory4Id,
                                ProductCategory5Id = o.ProductCategory5Id,
                                TakerId = o.TakerId,
                                OpportunitySourceId = o.OpportunitySourceId,
                                OwnerId = o.OwnerId,
                                Id = o.Id
							},
                         	ProductCategoryName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                         	ProductCategoryName1 = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                         	ProductCategoryName2 = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                         	ProductCategoryName3 = s4 == null || s4.Name == null ? "" : s4.Name.ToString(),
                         	ProductCategoryName4 = s5 == null || s5.Name == null ? "" : s5.Name.ToString(),
                         	UserName = s6 == null || s6.Name == null ? "" : s6.Name.ToString(),
                         	OpportunitySourceName = s7 == null || s7.Name == null ? "" : s7.Name.ToString(),
                         	UserName1 = s8 == null || s8.Name == null ? "" : s8.Name.ToString()
						 });

            var opportunityListDtos = await query.ToListAsync();

            return await _opportunitiesExcelExporter.ExportToFile(opportunityListDtos, input.SelectedColumns);
         }



      

		[AbpAuthorize(AppPermissions.Pages_Opportunities)]
         public async Task<PagedResultDto<OpportunityProductCategoryLookupTableDto>> GetAllProductCategoryForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupProductCategoryRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var productCategoryList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<OpportunityProductCategoryLookupTableDto>();
			foreach(var productCategory in productCategoryList){
				lookupTableDtoList.Add(new OpportunityProductCategoryLookupTableDto
				{
					Id = productCategory.Id,
					DisplayName =  productCategory.Name.ToString()
				});
			}

            return new PagedResultDto<OpportunityProductCategoryLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Opportunities)]
         public async Task<PagedResultDto<OpportunityUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupUserRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var userList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<OpportunityUserLookupTableDto>();
			foreach(var user in userList){
				lookupTableDtoList.Add(new OpportunityUserLookupTableDto
				{
					Id = user.Id,
					DisplayName =  user.Name.ToString()
				});
			}

            return new PagedResultDto<OpportunityUserLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Opportunities)]
         public async Task<PagedResultDto<OpportunityOpportunitySourceLookupTableDto>> GetAllOpportunitySourceForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupOpportunitySourceRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var opportunitySourceList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<OpportunityOpportunitySourceLookupTableDto>();
			foreach(var opportunitySource in opportunitySourceList){
				lookupTableDtoList.Add(new OpportunityOpportunitySourceLookupTableDto
				{
					Id = opportunitySource.Id.ToString(),
					DisplayName =  opportunitySource.Name.ToString()
				});
			}

            return new PagedResultDto<OpportunityOpportunitySourceLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

      

		[AbpAuthorize(AppPermissions.Pages_Opportunities_Create)]
         public async Task<OpportunityProductCategoryLookupTableDto> CreateProductCategoryForLookup(CreateProductCategoryForLookupInput input)
         {
            var productCategory = ObjectMapper.Map<ProductCategory>(input);

            await _lookupProductCategoryRepository.InsertAsync(productCategory);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new OpportunityProductCategoryLookupTableDto
            {
                Id = productCategory.Id,
                DisplayName = productCategory.Name.ToString()
            };
         }

		[AbpAuthorize(AppPermissions.Pages_Opportunities_Create)]
         public async Task<OpportunityOpportunitySourceLookupTableDto> CreateOpportunitySourceForLookup(CreateOpportunitySourceForLookupInput input)
         {
            var opportunitySource = ObjectMapper.Map<OpportunitySource>(input);

            await _lookupOpportunitySourceRepository.InsertAsync(opportunitySource);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new OpportunityOpportunitySourceLookupTableDto
            {
                Id = opportunitySource.Id.ToString(),
                DisplayName = opportunitySource.Name.ToString()
            };
         }

      

     
     
     
              public async Task<List<string>> GetOpportunityExcelColumnsToExcel()
                    {
                        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<OpportunityDto>());
                    }

}
