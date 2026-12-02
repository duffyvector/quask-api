using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Exporting;
using vectorapp.Exporting;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using vectorapp.ReferenceData;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_MessageTemplates)]
public class MessageTemplatesAppService(

                IRepository<MessageTemplate, Guid> messageTemplateRepository

                    , IRepository<TemplateRecordType, Guid> templateRecordTypeRepository

                    , IReferenceDataCacheManager referenceDataCacheManager

                    , IMessageTemplatesExcelExporter messageTemplatesExcelExporter

                )
             : vectorappAppServiceBase, IMessageTemplatesAppService
{

    private readonly IRepository<MessageTemplate, Guid> _messageTemplateRepository = messageTemplateRepository;
    private readonly IRepository<TemplateRecordType, Guid> _templateRecordTypeRepository = templateRecordTypeRepository;
    private readonly IReferenceDataCacheManager _referenceDataCacheManager = referenceDataCacheManager;

    private readonly IMessageTemplatesExcelExporter _messageTemplatesExcelExporter = messageTemplatesExcelExporter;

    public virtual async Task<PagedResultDto<GetMessageTemplateForViewDto>> GetAll(GetAllMessageTemplatesInput input)
    {

        var filteredMessageTemplates = _messageTemplateRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Message.Contains(input.Filter) || e.Name.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.MessageFilter), e => e.Message.Contains(input.MessageFilter))
                        .WhereIf(input.TemplateRecordTypeIdFilter.HasValue, e => e.TemplateRecordTypeId == input.TemplateRecordTypeIdFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(input.DisabledFilter.HasValue && input.DisabledFilter > -1, e => (input.DisabledFilter == 1 && e.Disabled) || (input.DisabledFilter == 0 && !e.Disabled));

        var pagedAndFilteredMessageTemplates = filteredMessageTemplates
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var messageTemplates = from o in pagedAndFilteredMessageTemplates
                               join o2 in _templateRecordTypeRepository.GetAll() on o.TemplateRecordTypeId equals o2.Id into j2
                               from s2 in j2.DefaultIfEmpty()
                               select new
                               {

                                   o.Message,
                                   o.TemplateRecordTypeId,
                                   o.TextMessagePurpose,
                                   o.Name,
                                   o.Disabled,
                                   TemplateRecordTypeName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                                   Id = o.Id
                               };

        var totalCount = await filteredMessageTemplates.CountAsync();

        var dbList = await messageTemplates.ToListAsync();
        var results = new List<GetMessageTemplateForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetMessageTemplateForViewDto()
            {
                MessageTemplate = new MessageTemplateDto
                {

                    Message = o.Message,
                    TemplateRecordTypeId = o.TemplateRecordTypeId,
                    TemplateRecordTypeName = o.TemplateRecordTypeName,
                    TextMessagePurpose = o.TextMessagePurpose,
                    Name = o.Name,
                    Disabled = o.Disabled,
                    Id = o.Id,
                },
                TemplateRecordTypeName = o.TemplateRecordTypeName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetMessageTemplateForViewDto>(
            totalCount,
            results
        );

    }

    [AbpAuthorize(AppPermissions.Pages_MessageTemplates_Edit)]
    public virtual async Task<GetMessageTemplateForEditOutput> GetMessageTemplateForEdit(EntityDto<Guid> input)
    {
        var messageTemplate = await _messageTemplateRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetMessageTemplateForEditOutput { MessageTemplate = ObjectMapper.Map<CreateOrEditMessageTemplateDto>(messageTemplate) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditMessageTemplateDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_MessageTemplates_Create)]
    protected virtual async Task Create(CreateOrEditMessageTemplateDto input)
    {
        var messageTemplate = ObjectMapper.Map<MessageTemplate>(input);

        if (AbpSession.TenantId != null)
        {
            messageTemplate.TenantId = (int?)AbpSession.TenantId;
        }

        await _messageTemplateRepository.InsertAsync(messageTemplate);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);

    }

    [AbpAuthorize(AppPermissions.Pages_MessageTemplates_Edit)]
    protected virtual async Task Update(CreateOrEditMessageTemplateDto input)
    {
        var messageTemplate = await _messageTemplateRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, messageTemplate);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);

    }

    [AbpAuthorize(AppPermissions.Pages_MessageTemplates_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _messageTemplateRepository.DeleteAsync(input.Id);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
    }

    public virtual async Task<FileDto> GetMessageTemplatesToExcel(GetAllMessageTemplatesForExcelInput input)
    {

        var filteredMessageTemplates = (await _messageTemplateRepository.GetAllReadonlyAsync())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Message.Contains(input.Filter) || e.Name.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.MessageFilter), e => e.Message.Contains(input.MessageFilter))
                    .WhereIf(input.TemplateRecordTypeIdFilter.HasValue, e => e.TemplateRecordTypeId == input.TemplateRecordTypeIdFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                    .WhereIf(input.DisabledFilter.HasValue && input.DisabledFilter > -1, e => (input.DisabledFilter == 1 && e.Disabled) || (input.DisabledFilter == 0 && !e.Disabled));

        var query = (from o in filteredMessageTemplates
                     join o2 in _templateRecordTypeRepository.GetAll() on o.TemplateRecordTypeId equals o2.Id into j2
                     from s2 in j2.DefaultIfEmpty()
                     select new GetMessageTemplateForViewDto()
                     {
                         MessageTemplate = new MessageTemplateDto
                         {
                             Message = o.Message,
                             TemplateRecordTypeId = o.TemplateRecordTypeId,
                             TemplateRecordTypeName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                             Name = o.Name,
                             Disabled = o.Disabled,
                             Id = o.Id
                         },
                         TemplateRecordTypeName = s2 == null || s2.Name == null ? "" : s2.Name.ToString()
                     });

        var messageTemplateListDtos = await query.ToListAsync();

        return await _messageTemplatesExcelExporter.ExportToFile(messageTemplateListDtos, input.SelectedColumns);
    }

    public async Task<List<string>> GetMessageTemplateExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<MessageTemplateDto>());
    }

}