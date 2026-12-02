using vectorapp.Configuration;


using System;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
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
using vectorapp.crm;
using vectorapp.CRM.Exporting;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes)]
public class TextMessageOutboxesAppService(
					
                IRepository<TextMessageOutbox, Guid> textMessageOutboxRepository
            
					, ITextMessageOutboxesExcelExporter textMessageOutboxesExcelExporter
					
						, IRepository<Connection,Guid> lookupConnectionRepository
					
					
                )
             : vectorappAppServiceBase, ITextMessageOutboxesAppService
{
     
				private readonly IRepository<TextMessageOutbox, Guid> _textMessageOutboxRepository = textMessageOutboxRepository;

				
				private readonly ITextMessageOutboxesExcelExporter _textMessageOutboxesExcelExporter = textMessageOutboxesExcelExporter;
			
				
						private readonly IRepository<Connection,Guid> _lookupConnectionRepository = lookupConnectionRepository;
					
				
            

     public virtual async Task<PagedResultDto<GetTextMessageOutboxForViewDto>> GetAll(GetAllTextMessageOutboxesInput input)
     {
        var filteredTextMessageOutboxes = ApplyFilters(_textMessageOutboxRepository.GetAll()
						.Include( e => e.ConnectionFk), input);

        var textMessageOutboxes = from o in filteredTextMessageOutboxes
                         join o1 in _lookupConnectionRepository.GetAll() on o.ConnectionId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
            select new
            {
              
                                o.ConversionId,
                                o.OutboxPriority,
                                o.TextMessageTemplateId,
                                o.OutboxStatus,
                                o.Message,
                                o.ErrorMessage,
                                o.SentDtm,
                                o.ScheduleDeliveryDtm,
                                o.MediaCount,
                                o.Attempts,
                                o.RelatedType,
                                o.ThreadId,
                                o.RelatedId,
              Id = o.Id,
                         	ConnectionName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
            };

        var pagedAndFilteredTextMessageOutboxes = textMessageOutboxes
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredTextMessageOutboxes.CountAsync();

        var dbList = await pagedAndFilteredTextMessageOutboxes.ToListAsync();
        var results = new List<GetTextMessageOutboxForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetTextMessageOutboxForViewDto()
            {
                TextMessageOutbox = new TextMessageOutboxDto
                {
                   
                                ConversionId = o.ConversionId,
                                OutboxPriority = o.OutboxPriority,
                                TextMessageTemplateId = o.TextMessageTemplateId,
                                OutboxStatus = o.OutboxStatus,
                                Message = o.Message,
                                ErrorMessage = o.ErrorMessage,
                                SentDtm = o.SentDtm,
                                ScheduleDeliveryDtm = o.ScheduleDeliveryDtm,
                                MediaCount = o.MediaCount,
                                Attempts = o.Attempts,
                                RelatedType = o.RelatedType,
                                ThreadId = o.ThreadId,
                                RelatedId = o.RelatedId,
                    Id = o.Id,
                },
                         	ConnectionName = o.ConnectionName
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetTextMessageOutboxForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetTextMessageOutboxForViewDto> GetTextMessageOutboxForView(EntityDto<Guid> input)
         {
            var textMessageOutbox = await _textMessageOutboxRepository.GetAsync(input.Id);

            var output = new GetTextMessageOutboxForViewDto { TextMessageOutbox = ObjectMapper.Map<TextMessageOutboxDto>(textMessageOutbox) };
			
							if (output.TextMessageOutbox.ConnectionId != null)
							{
								var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.TextMessageOutbox.ConnectionId);
								output.ConnectionName = _lookupConnection?.Name.ToString();
							}
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes_Edit)]
     public virtual async Task<GetTextMessageOutboxForEditOutput> GetTextMessageOutboxForEdit(EntityDto<Guid> input)
     {
        var textMessageOutbox = await _textMessageOutboxRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetTextMessageOutboxForEditOutput {TextMessageOutbox = ObjectMapper.Map<CreateOrEditTextMessageOutboxDto>(textMessageOutbox)};
        
        
							if (output.TextMessageOutbox.ConnectionId != null)
							{
								var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.TextMessageOutbox.ConnectionId);
								output.ConnectionName = _lookupConnection?.Name.ToString();
							}
						
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditTextMessageOutboxDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes_Create)]
     protected virtual async Task Create(CreateOrEditTextMessageOutboxDto input)
     {
        var textMessageOutbox = ObjectMapper.Map<TextMessageOutbox>(input);

        
			if (AbpSession.TenantId != null)
			{
				textMessageOutbox.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _textMessageOutboxRepository.InsertAsync(textMessageOutbox);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes_Edit)]
     protected virtual async Task Update(CreateOrEditTextMessageOutboxDto input)
     {
        var textMessageOutbox = await _textMessageOutboxRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, textMessageOutbox);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _textMessageOutboxRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<TextMessageOutbox> ApplyFilters(IQueryable<TextMessageOutbox> query, GetAllTextMessageOutboxesInput input)
      {
         var outboxPriorityFilter = input.OutboxPriorityFilter.HasValue
                        ? (OutboxPriority) input.OutboxPriorityFilter
                        : default;			
					var outboxStatusFilter = input.OutboxStatusFilter.HasValue
                        ? (OutboxStatus) input.OutboxStatusFilter
                        : default;			
					var relatedTypeFilter = input.RelatedTypeFilter.HasValue
                        ? (RelatedType) input.RelatedTypeFilter
                        : default;			
					
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.ConversionId.Contains(input.Filter) || e.Message.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.Media1.Contains(input.Filter) || e.Media2.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConversionIdFilter),  e => e.ConversionId.Contains(input.ConversionIdFilter))
						.WhereIf(input.OutboxPriorityFilter.HasValue && input.OutboxPriorityFilter > -1, e => e.OutboxPriority == outboxPriorityFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.TextMessageTemplateIdFilter.ToString()),  e => e.TextMessageTemplateId.ToString() == input.TextMessageTemplateIdFilter.ToString())
						.WhereIf(input.OutboxPriorityFilter.HasValue && input.OutboxPriorityFilter > -1, e => e.OutboxPriority == outboxPriorityFilter)
						.WhereIf(input.OutboxStatusFilter.HasValue && input.OutboxStatusFilter > -1, e => e.OutboxStatus == outboxStatusFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.MessageFilter),  e => e.Message.Contains(input.MessageFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter),  e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
						.WhereIf(input.MinSentDtmFilter != null, e => e.SentDtm >= input.MinSentDtmFilter)
						.WhereIf(input.MaxSentDtmFilter != null, e => e.SentDtm <= input.MaxSentDtmFilter)
						.WhereIf(input.MinScheduleDeliveryDtmFilter != null, e => e.ScheduleDeliveryDtm >= input.MinScheduleDeliveryDtmFilter)
						.WhereIf(input.MaxScheduleDeliveryDtmFilter != null, e => e.ScheduleDeliveryDtm <= input.MaxScheduleDeliveryDtmFilter)
						.WhereIf(input.MinMediaCountFilter != null, e => e.MediaCount >= input.MinMediaCountFilter)
						.WhereIf(input.MaxMediaCountFilter != null, e => e.MediaCount <= input.MaxMediaCountFilter)
						.WhereIf(input.MinAttemptsFilter != null, e => e.Attempts >= input.MinAttemptsFilter)
						.WhereIf(input.MaxAttemptsFilter != null, e => e.Attempts <= input.MaxAttemptsFilter)
						.WhereIf(input.RelatedTypeFilter.HasValue && input.RelatedTypeFilter > -1, e => e.RelatedType == relatedTypeFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ThreadIdFilter.ToString()),  e => e.ThreadId.ToString() == input.ThreadIdFilter.ToString())
						.WhereIf(!string.IsNullOrWhiteSpace(input.RelatedIdFilter.ToString()),  e => e.RelatedId.ToString() == input.RelatedIdFilter.ToString())
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionNameFilter), e => e.ConnectionFk != null && e.ConnectionFk.Name == input.ConnectionNameFilter);
      }
       

       

      

		public virtual async Task<FileDto> GetTextMessageOutboxesToExcel(GetAllTextMessageOutboxesForExcelInput input)
         {
			var outboxPriorityFilter = input.OutboxPriorityFilter.HasValue
                        ? (OutboxPriority) input.OutboxPriorityFilter
                        : default;			
					var outboxStatusFilter = input.OutboxStatusFilter.HasValue
                        ? (OutboxStatus) input.OutboxStatusFilter
                        : default;			
					var relatedTypeFilter = input.RelatedTypeFilter.HasValue
                        ? (RelatedType) input.RelatedTypeFilter
                        : default;			
					
			var filteredTextMessageOutboxes = (await _textMessageOutboxRepository.GetAllReadonlyAsync())
						.Include( e => e.ConnectionFk)
						.WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.ConversionId.Contains(input.Filter) || e.Message.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.Media1.Contains(input.Filter) || e.Media2.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConversionIdFilter),  e => e.ConversionId.Contains(input.ConversionIdFilter))
						.WhereIf(input.OutboxPriorityFilter.HasValue && input.OutboxPriorityFilter > -1, e => e.OutboxPriority == outboxPriorityFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.TextMessageTemplateIdFilter.ToString()),  e => e.TextMessageTemplateId.ToString() == input.TextMessageTemplateIdFilter.ToString())
						.WhereIf(input.OutboxPriorityFilter.HasValue && input.OutboxPriorityFilter > -1, e => e.OutboxPriority == outboxPriorityFilter)
						.WhereIf(input.OutboxStatusFilter.HasValue && input.OutboxStatusFilter > -1, e => e.OutboxStatus == outboxStatusFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.MessageFilter),  e => e.Message.Contains(input.MessageFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter),  e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
						.WhereIf(input.MinSentDtmFilter != null, e => e.SentDtm >= input.MinSentDtmFilter)
						.WhereIf(input.MaxSentDtmFilter != null, e => e.SentDtm <= input.MaxSentDtmFilter)
						.WhereIf(input.MinScheduleDeliveryDtmFilter != null, e => e.ScheduleDeliveryDtm >= input.MinScheduleDeliveryDtmFilter)
						.WhereIf(input.MaxScheduleDeliveryDtmFilter != null, e => e.ScheduleDeliveryDtm <= input.MaxScheduleDeliveryDtmFilter)
						.WhereIf(input.MinMediaCountFilter != null, e => e.MediaCount >= input.MinMediaCountFilter)
						.WhereIf(input.MaxMediaCountFilter != null, e => e.MediaCount <= input.MaxMediaCountFilter)
						.WhereIf(input.MinAttemptsFilter != null, e => e.Attempts >= input.MinAttemptsFilter)
						.WhereIf(input.MaxAttemptsFilter != null, e => e.Attempts <= input.MaxAttemptsFilter)
						.WhereIf(input.RelatedTypeFilter.HasValue && input.RelatedTypeFilter > -1, e => e.RelatedType == relatedTypeFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ThreadIdFilter.ToString()),  e => e.ThreadId.ToString() == input.ThreadIdFilter.ToString())
						.WhereIf(!string.IsNullOrWhiteSpace(input.RelatedIdFilter.ToString()),  e => e.RelatedId.ToString() == input.RelatedIdFilter.ToString())
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionNameFilter), e => e.ConnectionFk != null && e.ConnectionFk.Name == input.ConnectionNameFilter)
                        .WhereIf(input.ConnectionIdFilter != default, e => e.ConnectionId == input.ConnectionIdFilter);

			var query = (from o in filteredTextMessageOutboxes
                         join o1 in _lookupConnectionRepository.GetAll() on o.ConnectionId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         select new GetTextMessageOutboxForViewDto() { 
							TextMessageOutbox = new TextMessageOutboxDto
							{
                                ConversionId = o.ConversionId,
                                OutboxPriority = o.OutboxPriority,
                                TextMessageTemplateId = o.TextMessageTemplateId,
                                OutboxStatus = o.OutboxStatus,
                                Message = o.Message,
                                ErrorMessage = o.ErrorMessage,
                                SentDtm = o.SentDtm,
                                ScheduleDeliveryDtm = o.ScheduleDeliveryDtm,
                                MediaCount = o.MediaCount,
                                Attempts = o.Attempts,
                                RelatedType = o.RelatedType,
                                ThreadId = o.ThreadId,
                                RelatedId = o.RelatedId,
                                ConnectionId = o.ConnectionId,
                                Id = o.Id
							},
                         	ConnectionName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
						 });

            var textMessageOutboxListDtos = await query.ToListAsync();

            return await _textMessageOutboxesExcelExporter.ExportToFile(textMessageOutboxListDtos, input.SelectedColumns);
         }



      
								[AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes)]
								public async Task<List<TextMessageOutboxConnectionLookupTableDto>> GetAllConnectionForTableDropdown()
								{
									return await _lookupConnectionRepository.GetAll()
										.Select(connection => new TextMessageOutboxConnectionLookupTableDto
										{
											Id = connection.Id.ToString(),
											DisplayName = connection == null || connection.Name == null ? "" : connection.Name.ToString()
										}).ToListAsync();
								}
							

      

      

     
     
     
              public async Task<List<string>> GetTextMessageOutboxExcelColumnsToExcel()
                    {
                        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<TextMessageOutboxDto>());
                    }
            

     
}
