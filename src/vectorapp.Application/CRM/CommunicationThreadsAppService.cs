using vectorapp.Configuration;

using System;
using System.Linq;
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
using vectorapp.crm;
using vectorapp.CRM.Exporting;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_CommunicationThreads)]
public class CommunicationThreadsAppService(

                IRepository<CommunicationThread, Guid> communicationThreadRepository

                    , ICommunicationThreadsExcelExporter communicationThreadsExcelExporter

                        , IRepository<MessageTemplate, Guid> lookupMessageTemplateRepository

                        , IRepository<Contact, Guid> lookupContactRepository

                        , IRepository<ContactInformation, Guid> lookupContactInformationRepository

                )
             : vectorappAppServiceBase, ICommunicationThreadsAppService
{

    private readonly IRepository<CommunicationThread, Guid> _communicationThreadRepository = communicationThreadRepository;

    private readonly ICommunicationThreadsExcelExporter _communicationThreadsExcelExporter = communicationThreadsExcelExporter;

    private readonly IRepository<MessageTemplate, Guid> _lookupMessageTemplateRepository = lookupMessageTemplateRepository;

    private readonly IRepository<Contact, Guid> _lookupContactRepository = lookupContactRepository;

    private readonly IRepository<ContactInformation, Guid> _lookupContactInformationRepository = lookupContactInformationRepository;

    public virtual async Task<PagedResultDto<GetCommunicationThreadForViewDto>> GetAll(GetAllCommunicationThreadsInput input)
    {

        var filteredCommunicationThreads = _communicationThreadRepository.GetAll()
                        .Include(e => e.MessageTemplateFk)
                        .Include(e => e.ContactFk)
                        .Include(e => e.ContactInformationFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ContactPhoneNumber.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ContactPhoneNumberFilter), e => e.ContactPhoneNumber.Contains(input.ContactPhoneNumberFilter))
                        .WhereIf(input.MinLastMessageDtmFilter != null, e => e.LastMessageDtm >= input.MinLastMessageDtmFilter)
                        .WhereIf(input.MaxLastMessageDtmFilter != null, e => e.LastMessageDtm <= input.MaxLastMessageDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.MessageTemplateNameFilter), e => e.MessageTemplateFk != null && e.MessageTemplateFk.Name == input.MessageTemplateNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ContactFirstNameFilter), e => e.ContactFk != null && e.ContactFk.FirstName == input.ContactFirstNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ContactInformationDisplayPropertyFilter), e => false || e.ContactInformationFk.Type.Contains(input.ContactInformationDisplayPropertyFilter) || e.ContactInformationFk.Value.Contains(input.ContactInformationDisplayPropertyFilter) || e.ContactInformationFk.Label.Contains(input.ContactInformationDisplayPropertyFilter));

        var pagedAndFilteredCommunicationThreads = filteredCommunicationThreads
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var communicationThreads = from o in pagedAndFilteredCommunicationThreads
                                   join o1 in _lookupMessageTemplateRepository.GetAll() on o.MessageTemplateId equals o1.Id into j1
                                   from s1 in j1.DefaultIfEmpty()

                                   join o2 in _lookupContactRepository.GetAll() on o.ContactId equals o2.Id into j2
                                   from s2 in j2.DefaultIfEmpty()

                                   join o3 in _lookupContactInformationRepository.GetAll() on o.ContactInformationId equals o3.Id into j3
                                   from s3 in j3.DefaultIfEmpty()

                                   select new
                                   {

                                       o.ContactPhoneNumber,
                                       o.LastMessageDtm,
                                       Id = o.Id,
                                       MessageTemplateName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                                       ContactFirstName = s2 == null || s2.FirstName == null ? "" : s2.FirstName.ToString(),
                                       ContactInformationDisplayProperty = string.Format("{0} {1} {2}", s3 == null || s3.Type == null ? "" : s3.Type.ToString()
                       , s3 == null || s3.Value == null ? "" : s3.Value.ToString()
                       , s3 == null || s3.Label == null ? "" : s3.Label.ToString()
                       )
                                   };

        var totalCount = await filteredCommunicationThreads.CountAsync();

        var dbList = await communicationThreads.ToListAsync();
        var results = new List<GetCommunicationThreadForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetCommunicationThreadForViewDto()
            {
                CommunicationThread = new CommunicationThreadDto
                {

                    ContactPhoneNumber = o.ContactPhoneNumber,
                    LastMessageDtm = o.LastMessageDtm,
                    Id = o.Id,
                },
                MessageTemplateName = o.MessageTemplateName,
                ContactFirstName = o.ContactFirstName,
                ContactInformationDisplayProperty = o.ContactInformationDisplayProperty
            };

            results.Add(res);
        }

        return new PagedResultDto<GetCommunicationThreadForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetCommunicationThreadForViewDto> GetCommunicationThreadForView(EntityDto<Guid> input)
    {
        var communicationThread = await _communicationThreadRepository.GetAsync(input.Id);

        var output = new GetCommunicationThreadForViewDto { CommunicationThread = ObjectMapper.Map<CommunicationThreadDto>(communicationThread) };

        if (output.CommunicationThread.MessageTemplateId != null)
        {
            var _lookupMessageTemplate = await _lookupMessageTemplateRepository.FirstOrDefaultAsync((Guid)output.CommunicationThread.MessageTemplateId);
            output.MessageTemplateName = _lookupMessageTemplate?.Name.ToString();
        }

        if (output.CommunicationThread.ContactId != null)
        {
            var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.CommunicationThread.ContactId);
            output.ContactFirstName = _lookupContact?.FirstName.ToString();
        }

        if (output.CommunicationThread.ContactInformationId != null)
        {
            var _lookupContactInformation = await _lookupContactInformationRepository.FirstOrDefaultAsync((Guid)output.CommunicationThread.ContactInformationId);
            output.ContactInformationDisplayProperty = string.Format("{0} {1} {2}", _lookupContactInformation.Type, _lookupContactInformation.Value, _lookupContactInformation.Label);
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads_Edit)]
    public virtual async Task<GetCommunicationThreadForEditOutput> GetCommunicationThreadForEdit(EntityDto<Guid> input)
    {
        var communicationThread = await _communicationThreadRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetCommunicationThreadForEditOutput { CommunicationThread = ObjectMapper.Map<CreateOrEditCommunicationThreadDto>(communicationThread) };

        if (output.CommunicationThread.MessageTemplateId != null)
        {
            var _lookupMessageTemplate = await _lookupMessageTemplateRepository.FirstOrDefaultAsync((Guid)output.CommunicationThread.MessageTemplateId);
            output.MessageTemplateName = _lookupMessageTemplate?.Name.ToString();
        }

        if (output.CommunicationThread.ContactId != null)
        {
            var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.CommunicationThread.ContactId);
            output.ContactFirstName = _lookupContact?.FirstName.ToString();
        }

        if (output.CommunicationThread.ContactInformationId != null)
        {
            var _lookupContactInformation = await _lookupContactInformationRepository.FirstOrDefaultAsync((Guid)output.CommunicationThread.ContactInformationId);
            output.ContactInformationDisplayProperty = string.Format("{0} {1} {2}", _lookupContactInformation.Type, _lookupContactInformation.Value, _lookupContactInformation.Label);
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditCommunicationThreadDto input)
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

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads_Create)]
    protected virtual async Task Create(CreateOrEditCommunicationThreadDto input)
    {
        var communicationThread = ObjectMapper.Map<CommunicationThread>(input);

        if (AbpSession.TenantId != null)
        {
            communicationThread.TenantId = (int?)AbpSession.TenantId;
        }

        await _communicationThreadRepository.InsertAsync(communicationThread);

    }

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads_Edit)]
    protected virtual async Task Update(CreateOrEditCommunicationThreadDto input)
    {
        var communicationThread = await _communicationThreadRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, communicationThread);

    }

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _communicationThreadRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetCommunicationThreadsToExcel(GetAllCommunicationThreadsForExcelInput input)
    {

        var filteredCommunicationThreads = (await _communicationThreadRepository.GetAllReadonlyAsync())
                    .Include(e => e.MessageTemplateFk)
                    .Include(e => e.ContactFk)
                    .Include(e => e.ContactInformationFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ContactPhoneNumber.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ContactPhoneNumberFilter), e => e.ContactPhoneNumber.Contains(input.ContactPhoneNumberFilter))
                    .WhereIf(input.MinLastMessageDtmFilter != null, e => e.LastMessageDtm >= input.MinLastMessageDtmFilter)
                    .WhereIf(input.MaxLastMessageDtmFilter != null, e => e.LastMessageDtm <= input.MaxLastMessageDtmFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.MessageTemplateNameFilter), e => e.MessageTemplateFk != null && e.MessageTemplateFk.Name == input.MessageTemplateNameFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ContactFirstNameFilter), e => e.ContactFk != null && e.ContactFk.FirstName == input.ContactFirstNameFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ContactInformationDisplayPropertyFilter), e => false || e.ContactInformationFk.Type.Contains(input.ContactInformationDisplayPropertyFilter) || e.ContactInformationFk.Value.Contains(input.ContactInformationDisplayPropertyFilter) || e.ContactInformationFk.Label.Contains(input.ContactInformationDisplayPropertyFilter))
                    .WhereIf(input.MessageTemplateIdFilter.HasValue, e => e.MessageTemplateId == input.MessageTemplateIdFilter)
                    .WhereIf(input.ContactIdFilter.HasValue, e => e.ContactId == input.ContactIdFilter)
                    .WhereIf(input.ContactInformationIdFilter.HasValue, e => e.ContactInformationId == input.ContactInformationIdFilter);

        var query = (from o in filteredCommunicationThreads
                     join o1 in _lookupMessageTemplateRepository.GetAll() on o.MessageTemplateId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     join o2 in _lookupContactRepository.GetAll() on o.ContactId equals o2.Id into j2
                     from s2 in j2.DefaultIfEmpty()

                     join o3 in _lookupContactInformationRepository.GetAll() on o.ContactInformationId equals o3.Id into j3
                     from s3 in j3.DefaultIfEmpty()

                     select new GetCommunicationThreadForViewDto()
                     {
                         CommunicationThread = new CommunicationThreadDto
                         {
                             ContactPhoneNumber = o.ContactPhoneNumber,
                             LastMessageDtm = o.LastMessageDtm,
                             MessageTemplateId = o.MessageTemplateId,
                             ContactId = o.ContactId,
                             ContactInformationId = o.ContactInformationId,
                             Id = o.Id
                         },
                         MessageTemplateName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                         ContactFirstName = s2 == null || s2.FirstName == null ? "" : s2.FirstName.ToString(),
                         ContactInformationDisplayProperty = string.Format("{0} {1} {2}", s3 == null || s3.Type == null ? "" : s3.Type.ToString()
    , s3 == null || s3.Value == null ? "" : s3.Value.ToString()
    , s3 == null || s3.Label == null ? "" : s3.Label.ToString()
    )
                     });

        var communicationThreadListDtos = await query.ToListAsync();

        return await _communicationThreadsExcelExporter.ExportToFile(communicationThreadListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads)]
    public async Task<PagedResultDto<CommunicationThreadMessageTemplateLookupTableDto>> GetAllMessageTemplateForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupMessageTemplateRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var messageTemplateList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<CommunicationThreadMessageTemplateLookupTableDto>();
        foreach (var messageTemplate in messageTemplateList)
        {
            lookupTableDtoList.Add(new CommunicationThreadMessageTemplateLookupTableDto
            {
                Id = messageTemplate.Id.ToString(),
                DisplayName = messageTemplate.Name.ToString()
            });
        }

        return new PagedResultDto<CommunicationThreadMessageTemplateLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads)]
    public async Task<PagedResultDto<CommunicationThreadContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupContactRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.FirstName != null && e.FirstName.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var contactList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<CommunicationThreadContactLookupTableDto>();
        foreach (var contact in contactList)
        {
            lookupTableDtoList.Add(new CommunicationThreadContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = contact.FirstName.ToString()
            });
        }

        return new PagedResultDto<CommunicationThreadContactLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_CommunicationThreads)]
    public async Task<PagedResultDto<CommunicationThreadContactInformationLookupTableDto>> GetAllContactInformationForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupContactInformationRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Type.Contains(input.Filter) || e.Value.Contains(input.Filter) || e.Label.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var contactInformationList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<CommunicationThreadContactInformationLookupTableDto>();
        foreach (var contactInformation in contactInformationList)
        {
            lookupTableDtoList.Add(new CommunicationThreadContactInformationLookupTableDto
            {
                Id = contactInformation.Id.ToString(),
                DisplayName = string.Format("{0} {1} {2}", contactInformation.Type, contactInformation.Value, contactInformation.Label)
            });
        }

        return new PagedResultDto<CommunicationThreadContactInformationLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetCommunicationThreadExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<CommunicationThreadDto>());
    }

}