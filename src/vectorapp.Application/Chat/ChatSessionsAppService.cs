using vectorapp.Configuration;
using vectorapp.crm;

using vectorapp.Enums;
using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Chat.Exporting;
using vectorapp.Exporting;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;

namespace vectorapp.Chat;

[AbpAuthorize(AppPermissions.Pages_ChatSessions)]
public class ChatSessionsAppService(

                IRepository<ChatSession, Guid> chatSessionRepository

                    , IChatSessionsExcelExporter chatSessionsExcelExporter

                        , IRepository<Dataset, Guid> lookupDatasetRepository

                        , IRepository<Contact, Guid> lookupContactRepository

                )
             : vectorappAppServiceBase, IChatSessionsAppService
{

    private readonly IRepository<ChatSession, Guid> _chatSessionRepository = chatSessionRepository;

    private readonly IChatSessionsExcelExporter _chatSessionsExcelExporter = chatSessionsExcelExporter;

    private readonly IRepository<Dataset, Guid> _lookupDatasetRepository = lookupDatasetRepository;

    private readonly IRepository<Contact, Guid> _lookupContactRepository = lookupContactRepository;

    public virtual async Task<PagedResultDto<GetChatSessionForViewDto>> GetAll(GetAllChatSessionsInput input)
    {
        var conversationStateFilter = input.ConversationStateFilter.HasValue
                        ? (ChatConversationState)input.ConversationStateFilter
                        : default;

        var filteredChatSessions = _chatSessionRepository.GetAll()
                        .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ChatIntentType.Contains(input.Filter) || e.PageURL.Contains(input.Filter) || e.UserAgent.Contains(input.Filter) || e.Name.Contains(input.Filter) || e.Phone.Contains(input.Filter) || e.Email.Contains(input.Filter) || e.PostalCode.Contains(input.Filter) || e.County.Contains(input.Filter) || e.State.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ChatIntentTypeFilter), e => e.ChatIntentType.Contains(input.ChatIntentTypeFilter))
                        .WhereIf(input.ConversationStateFilter.HasValue && input.ConversationStateFilter > -1, e => e.ConversationState == conversationStateFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PageURLFilter), e => e.PageURL.Contains(input.PageURLFilter))
                        .WhereIf(input.MinLastActivityAtFilter != null, e => e.LastActivityAt >= input.MinLastActivityAtFilter)
                        .WhereIf(input.MaxLastActivityAtFilter != null, e => e.LastActivityAt <= input.MaxLastActivityAtFilter)
                        .WhereIf(input.MinEndedAtFilter != null, e => e.EndedAt >= input.MinEndedAtFilter)
                        .WhereIf(input.MaxEndedAtFilter != null, e => e.EndedAt <= input.MaxEndedAtFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.UserAgentFilter), e => e.UserAgent.Contains(input.UserAgentFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PhoneFilter), e => e.Phone.Contains(input.PhoneFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.EmailFilter), e => e.Email.Contains(input.EmailFilter))
                        .WhereIf(input.TCPAFilter.HasValue && input.TCPAFilter > -1, e => (input.TCPAFilter == 1 && e.TCPA) || (input.TCPAFilter == 0 && !e.TCPA))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PostalCodeFilter), e => e.PostalCode.Contains(input.PostalCodeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CountyFilter), e => e.County.Contains(input.CountyFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StateFilter), e => e.State.Contains(input.StateFilter))
                        .WhereIf(input.DatasetIdFilter != null, e => e.DatasetId == input.DatasetIdFilter)
                        .WhereIf(input.ContactIdFilter != null, e => e.ContactId == input.ContactIdFilter);

        var pagedAndFilteredChatSessions = filteredChatSessions
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var chatSessions = from o in pagedAndFilteredChatSessions
                           join o1 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                           from s1 in j1.DefaultIfEmpty()
                           join o2 in _lookupContactRepository.GetAll() on o.ContactId equals o2.Id into j2
                           from s2 in j2.DefaultIfEmpty()

                           select new
                           {

                               o.ChatIntentType,
                               o.ConversationState,
                               o.PageURL,
                               o.LastActivityAt,
                               o.EndedAt,
                               o.UserAgent,
                               o.Name,
                               o.Phone,
                               o.Email,
                               o.TCPA,
                               o.PostalCode,
                               o.County,
                               o.State,
                               o.DatasetId,
                               o.ContactId,
                               o.ProvidedImagesJson,
                               Id = o.Id,
                               DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                               ContactFirstName = s2 == null ? "" : s2.FirstName,
                               ContactLastName = s2 == null ? "" : s2.LastName
                           };

        var totalCount = await filteredChatSessions.CountAsync();

        var dbList = await chatSessions.ToListAsync();
        var results = new List<GetChatSessionForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetChatSessionForViewDto()
            {
                ChatSession = new ChatSessionDto
                {

                    ChatIntentType = o.ChatIntentType,
                    ConversationState = o.ConversationState,
                    PageURL = o.PageURL,
                    LastActivityAt = o.LastActivityAt,
                    EndedAt = o.EndedAt,
                    UserAgent = o.UserAgent,
                    Name = o.Name,
                    Phone = o.Phone,
                    Email = o.Email,
                    TCPA = o.TCPA,
                    PostalCode = o.PostalCode,
                    County = o.County,
                    State = o.State,
                    DatasetId = o.DatasetId,
                    ContactId = o.ContactId,
                    Id = o.Id,
                },
                DatasetName = o.DatasetName,
                ContactDisplayName = FormatContactName(o.ContactFirstName, o.ContactLastName),
                Images = ProvidedImageJson.Deserialize(o.ProvidedImagesJson)
            };

            results.Add(res);
        }

        return new PagedResultDto<GetChatSessionForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetChatSessionForViewDto> GetChatSessionForView(EntityDto<Guid> input)
    {
        var chatSession = await _chatSessionRepository.GetAsync(input.Id);

        var output = new GetChatSessionForViewDto { ChatSession = ObjectMapper.Map<ChatSessionDto>(chatSession) };
        output.Images = ProvidedImageJson.Deserialize(chatSession.ProvidedImagesJson);

        if (output.ChatSession.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.ChatSession.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        if (chatSession.ContactId.HasValue)
        {
            var contact = await _lookupContactRepository.FirstOrDefaultAsync(chatSession.ContactId.Value);
            output.ContactDisplayName = FormatContactName(contact?.FirstName, contact?.LastName);
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ChatSessions_Edit)]
    public virtual async Task<GetChatSessionForEditOutput> GetChatSessionForEdit(EntityDto<Guid> input)
    {
        var chatSession = await _chatSessionRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetChatSessionForEditOutput { ChatSession = ObjectMapper.Map<CreateOrEditChatSessionDto>(chatSession) };

        if (output.ChatSession.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.ChatSession.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditChatSessionDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ChatSessions_Create)]
    protected virtual async Task Create(CreateOrEditChatSessionDto input)
    {
        var chatSession = ObjectMapper.Map<ChatSession>(input);

        if (AbpSession.TenantId != null)
        {
            chatSession.TenantId = (int?)AbpSession.TenantId;
        }

        await _chatSessionRepository.InsertAsync(chatSession);

    }

    [AbpAuthorize(AppPermissions.Pages_ChatSessions_Edit)]
    protected virtual async Task Update(CreateOrEditChatSessionDto input)
    {
        var chatSession = await _chatSessionRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, chatSession);

    }

    [AbpAuthorize(AppPermissions.Pages_ChatSessions_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _chatSessionRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetChatSessionsToExcel(GetAllChatSessionsForExcelInput input)
    {
        var conversationStateFilter = input.ConversationStateFilter.HasValue
                    ? (ChatConversationState)input.ConversationStateFilter
                    : default;

        var filteredChatSessions = (await _chatSessionRepository.GetAllReadonlyAsync())
                    .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ChatIntentType.Contains(input.Filter) || e.PageURL.Contains(input.Filter) || e.UserAgent.Contains(input.Filter) || e.Name.Contains(input.Filter) || e.Phone.Contains(input.Filter) || e.Email.Contains(input.Filter) || e.PostalCode.Contains(input.Filter) || e.County.Contains(input.Filter) || e.State.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ChatIntentTypeFilter), e => e.ChatIntentType.Contains(input.ChatIntentTypeFilter))
                    .WhereIf(input.ConversationStateFilter.HasValue && input.ConversationStateFilter > -1, e => e.ConversationState == conversationStateFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.PageURLFilter), e => e.PageURL.Contains(input.PageURLFilter))
                    .WhereIf(input.MinLastActivityAtFilter != null, e => e.LastActivityAt >= input.MinLastActivityAtFilter)
                    .WhereIf(input.MaxLastActivityAtFilter != null, e => e.LastActivityAt <= input.MaxLastActivityAtFilter)
                    .WhereIf(input.MinEndedAtFilter != null, e => e.EndedAt >= input.MinEndedAtFilter)
                    .WhereIf(input.MaxEndedAtFilter != null, e => e.EndedAt <= input.MaxEndedAtFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.UserAgentFilter), e => e.UserAgent.Contains(input.UserAgentFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.PhoneFilter), e => e.Phone.Contains(input.PhoneFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.EmailFilter), e => e.Email.Contains(input.EmailFilter))
                    .WhereIf(input.TCPAFilter.HasValue && input.TCPAFilter > -1, e => (input.TCPAFilter == 1 && e.TCPA) || (input.TCPAFilter == 0 && !e.TCPA))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.PostalCodeFilter), e => e.PostalCode.Contains(input.PostalCodeFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.CountyFilter), e => e.County.Contains(input.CountyFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.StateFilter), e => e.State.Contains(input.StateFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter)
                    .WhereIf(input.DatasetIdFilter != null, e => e.DatasetId == input.DatasetIdFilter)
                    .WhereIf(input.ContactIdFilter != null, e => e.ContactId == input.ContactIdFilter);

        var query = (from o in filteredChatSessions
                     join o1 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new GetChatSessionForViewDto()
                     {
                         ChatSession = new ChatSessionDto
                         {
                             ChatIntentType = o.ChatIntentType,
                             ConversationState = o.ConversationState,
                             PageURL = o.PageURL,
                             LastActivityAt = o.LastActivityAt,
                             EndedAt = o.EndedAt,
                             UserAgent = o.UserAgent,
                             Name = o.Name,
                             Phone = o.Phone,
                             Email = o.Email,
                             TCPA = o.TCPA,
                             PostalCode = o.PostalCode,
                             County = o.County,
                             State = o.State,
                             DatasetId = o.DatasetId,
                             Id = o.Id
                         },
                         DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                     });

        var chatSessionListDtos = await query.ToListAsync();

        return await _chatSessionsExcelExporter.ExportToFile(chatSessionListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_ChatSessions)]
    public async Task<PagedResultDto<ChatSessionDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupDatasetRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ChatSessionDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new ChatSessionDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<ChatSessionDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetChatSessionExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ChatSessionDto>());
    }

    [AbpAuthorize(AppPermissions.Pages_ChatSessions)]
    public async Task<PagedResultDto<ChatSessionContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookupContactRepository.GetAll().WhereIf(
            !string.IsNullOrWhiteSpace(input.Filter),
            e => (e.FirstName != null && e.FirstName.Contains(input.Filter))
                || (e.LastName != null && e.LastName.Contains(input.Filter))
                || ((e.FirstName + " " + e.LastName).Contains(input.Filter)));

        var totalCount = await query.CountAsync();

        var contactList = await query
            .OrderBy(input.Sorting ?? "lastName asc")
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ChatSessionContactLookupTableDto>();
        foreach (var contact in contactList)
        {
            lookupTableDtoList.Add(new ChatSessionContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = FormatContactName(contact.FirstName, contact.LastName)
            });
        }

        return new PagedResultDto<ChatSessionContactLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    private static string FormatContactName(string firstName, string lastName)
    {
        return $"{firstName} {lastName}".Trim();
    }

}