using vectorapp.Configuration;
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

[AbpAuthorize(AppPermissions.Pages_ChatMessages)]
public class ChatMessagesAppService(

                IRepository<ChatMessage, Guid> chatMessageRepository

                    , IChatMessagesExcelExporter chatMessagesExcelExporter

                        , IRepository<ChatSession, Guid> lookupChatSessionRepository

                        , IRepository<Dataset, Guid> lookupDatasetRepository

                )
             : vectorappAppServiceBase, IChatMessagesAppService
{

    private readonly IRepository<ChatMessage, Guid> _chatMessageRepository = chatMessageRepository;

    private readonly IChatMessagesExcelExporter _chatMessagesExcelExporter = chatMessagesExcelExporter;

    private readonly IRepository<ChatSession, Guid> _lookupChatSessionRepository = lookupChatSessionRepository;

    private readonly IRepository<Dataset, Guid> _lookupDatasetRepository = lookupDatasetRepository;

    public virtual async Task<PagedResultDto<GetChatMessageForViewDto>> GetAll(GetAllChatMessagesInput input)
    {
        var stateAtSendFilter = input.StateAtSendFilter.HasValue
                        ? (ChatConversationState)input.StateAtSendFilter
                        : default;

        var filteredChatMessages = _chatMessageRepository.GetAll()
                        .Include(e => e.ChatSessionFk)
                        .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Content.Contains(input.Filter) || e.MessageRole.Contains(input.Filter))
                        .WhereIf(input.StateAtSendFilter.HasValue && input.StateAtSendFilter > -1, e => e.StateAtSend == stateAtSendFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ContentFilter), e => e.Content.Contains(input.ContentFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.MessageRoleFilter), e => e.MessageRole.Contains(input.MessageRoleFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ChatSessionNameFilter), e => e.ChatSessionFk != null && e.ChatSessionFk.Name == input.ChatSessionNameFilter)
                        .WhereIf(input.DatasetIdFilter != null, e => e.DatasetId == input.DatasetIdFilter)
                        .WhereIf(input.ChatSessionIdFilter != null, e => e.ChatSessionId == input.ChatSessionIdFilter);

        var pagedAndFilteredChatMessages = filteredChatMessages
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var chatMessages = from o in pagedAndFilteredChatMessages
                           join o1 in _lookupChatSessionRepository.GetAll() on o.ChatSessionId equals o1.Id into j1
                           from s1 in j1.DefaultIfEmpty()

                           join o2 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o2.Id into j2
                           from s2 in j2.DefaultIfEmpty()

                           select new
                           {

                               o.StateAtSend,
                               o.Content,
                               o.MessageRole,
                               o.ChatSessionId,
                               o.DatasetId,
                               o.ProvidedImagesJson,
                               Id = o.Id,
                               ChatSessionName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                               DatasetName = s2 == null || s2.Name == null ? "" : s2.Name.ToString()
                           };

        var totalCount = await filteredChatMessages.CountAsync();

        var dbList = await chatMessages.ToListAsync();
        var results = new List<GetChatMessageForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetChatMessageForViewDto()
            {
                ChatMessage = new ChatMessageDto
                {

                    StateAtSend = o.StateAtSend,
                    Content = o.Content,
                    MessageRole = o.MessageRole,
                    ChatSessionId = o.ChatSessionId,
                    DatasetId = o.DatasetId,
                    Images = ProvidedImageJson.Deserialize(o.ProvidedImagesJson),
                    Id = o.Id,
                },
                ChatSessionName = o.ChatSessionName,
                DatasetName = o.DatasetName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetChatMessageForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetChatMessageForViewDto> GetChatMessageForView(EntityDto<Guid> input)
    {
        var chatMessage = await _chatMessageRepository.GetAsync(input.Id);

        var output = new GetChatMessageForViewDto { ChatMessage = ObjectMapper.Map<ChatMessageDto>(chatMessage) };
        output.ChatMessage.Images = ProvidedImageJson.Deserialize(chatMessage.ProvidedImagesJson);

        if (output.ChatMessage.ChatSessionId != null)
        {
            var _lookupChatSession = await _lookupChatSessionRepository.FirstOrDefaultAsync((Guid)output.ChatMessage.ChatSessionId);
            output.ChatSessionName = _lookupChatSession?.Name.ToString();
        }

        if (output.ChatMessage.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.ChatMessage.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ChatMessages_Edit)]
    public virtual async Task<GetChatMessageForEditOutput> GetChatMessageForEdit(EntityDto<Guid> input)
    {
        var chatMessage = await _chatMessageRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetChatMessageForEditOutput { ChatMessage = ObjectMapper.Map<CreateOrEditChatMessageDto>(chatMessage) };

        if (output.ChatMessage.ChatSessionId != null)
        {
            var _lookupChatSession = await _lookupChatSessionRepository.FirstOrDefaultAsync((Guid)output.ChatMessage.ChatSessionId);
            output.ChatSessionName = _lookupChatSession?.Name.ToString();
        }

        if (output.ChatMessage.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.ChatMessage.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditChatMessageDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ChatMessages_Create)]
    protected virtual async Task Create(CreateOrEditChatMessageDto input)
    {
        var chatMessage = ObjectMapper.Map<ChatMessage>(input);

        if (AbpSession.TenantId != null)
        {
            chatMessage.TenantId = (int?)AbpSession.TenantId;
        }

        await _chatMessageRepository.InsertAsync(chatMessage);

    }

    [AbpAuthorize(AppPermissions.Pages_ChatMessages_Edit)]
    protected virtual async Task Update(CreateOrEditChatMessageDto input)
    {
        var chatMessage = await _chatMessageRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, chatMessage);

    }

    [AbpAuthorize(AppPermissions.Pages_ChatMessages_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _chatMessageRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetChatMessagesToExcel(GetAllChatMessagesForExcelInput input)
    {
        var stateAtSendFilter = input.StateAtSendFilter.HasValue
                    ? (ChatConversationState)input.StateAtSendFilter
                    : default;

        var filteredChatMessages = (await _chatMessageRepository.GetAllReadonlyAsync())
                    .Include(e => e.ChatSessionFk)
                    .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Content.Contains(input.Filter) || e.MessageRole.Contains(input.Filter))
                    .WhereIf(input.StateAtSendFilter.HasValue && input.StateAtSendFilter > -1, e => e.StateAtSend == stateAtSendFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ContentFilter), e => e.Content.Contains(input.ContentFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.MessageRoleFilter), e => e.MessageRole.Contains(input.MessageRoleFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ChatSessionNameFilter), e => e.ChatSessionFk != null && e.ChatSessionFk.Name == input.ChatSessionNameFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter)
                    .WhereIf(input.ChatSessionIdFilter.HasValue, e => e.ChatSessionId == input.ChatSessionIdFilter)
                    .WhereIf(input.DatasetIdFilter.HasValue, e => e.DatasetId == input.DatasetIdFilter);

        var query = (from o in filteredChatMessages
                     join o1 in _lookupChatSessionRepository.GetAll() on o.ChatSessionId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     join o2 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o2.Id into j2
                     from s2 in j2.DefaultIfEmpty()

                     select new GetChatMessageForViewDto()
                     {
                         ChatMessage = new ChatMessageDto
                         {
                             StateAtSend = o.StateAtSend,
                             Content = o.Content,
                             MessageRole = o.MessageRole,
                             ChatSessionId = o.ChatSessionId,
                             DatasetId = o.DatasetId,
                             Id = o.Id
                         },
                         ChatSessionName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                         DatasetName = s2 == null || s2.Name == null ? "" : s2.Name.ToString()
                     });

        var chatMessageListDtos = await query.ToListAsync();

        return await _chatMessagesExcelExporter.ExportToFile(chatMessageListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_ChatMessages)]
    public async Task<PagedResultDto<ChatMessageChatSessionLookupTableDto>> GetAllChatSessionForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupChatSessionRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var chatSessionList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ChatMessageChatSessionLookupTableDto>();
        foreach (var chatSession in chatSessionList)
        {
            lookupTableDtoList.Add(new ChatMessageChatSessionLookupTableDto
            {
                Id = chatSession.Id.ToString(),
                DisplayName = chatSession.Name.ToString()
            });
        }

        return new PagedResultDto<ChatMessageChatSessionLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_ChatMessages)]
    public async Task<PagedResultDto<ChatMessageDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupDatasetRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ChatMessageDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new ChatMessageDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<ChatMessageDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetChatMessageExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ChatMessageDto>());
    }

}