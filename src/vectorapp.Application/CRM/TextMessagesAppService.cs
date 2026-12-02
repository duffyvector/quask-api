using vectorapp.Authorization.Users;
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

[AbpAuthorize(AppPermissions.Pages_TextMessages)]
public class TextMessagesAppService(

                IRepository<TextMessage, Guid> textMessageRepository

                    , ITextMessagesExcelExporter textMessagesExcelExporter

                        , IRepository<CommunicationThread, Guid> lookupCommunicationThreadRepository

                        , IRepository<User, long> lookupUserRepository

                        , IRepository<MessageTemplate, Guid> lookupMessageTemplateRepository

                )
             : vectorappAppServiceBase, ITextMessagesAppService
{

    private readonly IRepository<TextMessage, Guid> _textMessageRepository = textMessageRepository;

    private readonly ITextMessagesExcelExporter _textMessagesExcelExporter = textMessagesExcelExporter;

    private readonly IRepository<CommunicationThread, Guid> _lookupCommunicationThreadRepository = lookupCommunicationThreadRepository;

    private readonly IRepository<User, long> _lookupUserRepository = lookupUserRepository;

    private readonly IRepository<MessageTemplate, Guid> _lookupMessageTemplateRepository = lookupMessageTemplateRepository;

    public virtual async Task<PagedResultDto<GetTextMessageForViewDto>> GetAll(GetAllTextMessagesInput input)
    {

        var filteredTextMessages = _textMessageRepository.GetAll()
                        .Include(e => e.CommunicationThreadFk)
                        .Include(e => e.SenderUserFk)
                        .Include(e => e.MessageTemplateFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.AuthorType.Contains(input.Filter) || e.Purpose.Contains(input.Filter) || e.DispatchStatus.Contains(input.Filter) || e.AttachmentsJson.Contains(input.Filter) || e.DispatchError.Contains(input.Filter) || e.Sid.Contains(input.Filter) || e.AccountSid.Contains(input.Filter) || e.MessagingServiceSid.Contains(input.Filter) || e.FromNumber.Contains(input.Filter) || e.ToNumber.Contains(input.Filter) || e.Body.Contains(input.Filter) || e.Direction.Contains(input.Filter) || e.Status.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.PriceUnit.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AuthorTypeFilter), e => e.AuthorType.Contains(input.AuthorTypeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PurposeFilter), e => e.Purpose.Contains(input.PurposeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ClientRequestIdFilter.ToString()), e => e.ClientRequestId.ToString() == input.ClientRequestIdFilter.ToString())
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DispatchStatusFilter), e => e.DispatchStatus.Contains(input.DispatchStatusFilter))
                        .WhereIf(input.MinScheduleForDtmFilter != null, e => e.ScheduleForDtm >= input.MinScheduleForDtmFilter)
                        .WhereIf(input.MaxScheduleForDtmFilter != null, e => e.ScheduleForDtm <= input.MaxScheduleForDtmFilter)
                        .WhereIf(input.MinOccurredAtDtmFilter != null, e => e.OccurredAtDtm >= input.MinOccurredAtDtmFilter)
                        .WhereIf(input.MaxOccurredAtDtmFilter != null, e => e.OccurredAtDtm <= input.MaxOccurredAtDtmFilter)
                        .WhereIf(input.MinDeliveredAtDtmFilter != null, e => e.DeliveredAtDtm >= input.MinDeliveredAtDtmFilter)
                        .WhereIf(input.MaxDeliveredAtDtmFilter != null, e => e.DeliveredAtDtm <= input.MaxDeliveredAtDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AttachmentsJsonFilter), e => e.AttachmentsJson.Contains(input.AttachmentsJsonFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DispatchErrorFilter), e => e.DispatchError.Contains(input.DispatchErrorFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SidFilter), e => e.Sid.Contains(input.SidFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AccountSidFilter), e => e.AccountSid.Contains(input.AccountSidFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.MessagingServiceSidFilter), e => e.MessagingServiceSid.Contains(input.MessagingServiceSidFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FromNumberFilter), e => e.FromNumber.Contains(input.FromNumberFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ToNumberFilter), e => e.ToNumber.Contains(input.ToNumberFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.BodyFilter), e => e.Body.Contains(input.BodyFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DirectionFilter), e => e.Direction.Contains(input.DirectionFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter), e => e.Status.Contains(input.StatusFilter))
                        .WhereIf(input.MinNumSegmentsFilter != null, e => e.NumSegments >= input.MinNumSegmentsFilter)
                        .WhereIf(input.MaxNumSegmentsFilter != null, e => e.NumSegments <= input.MaxNumSegmentsFilter)
                        .WhereIf(input.MinNumMediaFilter != null, e => e.NumMedia >= input.MinNumMediaFilter)
                        .WhereIf(input.MaxNumMediaFilter != null, e => e.NumMedia <= input.MaxNumMediaFilter)
                        .WhereIf(input.MinSentDtmFilter != null, e => e.SentDtm >= input.MinSentDtmFilter)
                        .WhereIf(input.MaxSentDtmFilter != null, e => e.SentDtm <= input.MaxSentDtmFilter)
                        .WhereIf(input.MinErrorCodeFilter != null, e => e.ErrorCode >= input.MinErrorCodeFilter)
                        .WhereIf(input.MaxErrorCodeFilter != null, e => e.ErrorCode <= input.MaxErrorCodeFilter)
                        .WhereIf(input.ContactIdFilter != null, e => e.ContactId == input.ContactIdFilter)

                        .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                        .WhereIf(input.MinPriceFilter != null, e => e.Price >= input.MinPriceFilter)
                        .WhereIf(input.MaxPriceFilter != null, e => e.Price <= input.MaxPriceFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PriceUnitFilter), e => e.PriceUnit.Contains(input.PriceUnitFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CommunicationThreadContactPhoneNumberFilter), e => e.CommunicationThreadFk != null && e.CommunicationThreadFk.ContactPhoneNumber == input.CommunicationThreadContactPhoneNumberFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.SenderUserFk != null && e.SenderUserFk.Name == input.UserNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.MessageTemplateNameFilter), e => e.MessageTemplateFk != null && e.MessageTemplateFk.Name == input.MessageTemplateNameFilter);

        var pagedAndFilteredTextMessages = filteredTextMessages
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var textMessages = from o in pagedAndFilteredTextMessages
                           join o1 in _lookupCommunicationThreadRepository.GetAll() on o.CommunicationThreadId equals o1.Id into j1
                           from s1 in j1.DefaultIfEmpty()

                           join o2 in _lookupUserRepository.GetAll() on o.SenderUserId equals o2.Id into j2
                           from s2 in j2.DefaultIfEmpty()

                           join o3 in _lookupMessageTemplateRepository.GetAll() on o.MessageTemplateId equals o3.Id into j3
                           from s3 in j3.DefaultIfEmpty()

                           select new
                           {

                               o.AuthorType,
                               o.Purpose,
                               o.ClientRequestId,
                               o.DispatchStatus,
                               o.ScheduleForDtm,
                               o.OccurredAtDtm,
                               o.DeliveredAtDtm,
                               o.AttachmentsJson,
                               o.DispatchError,
                               o.Sid,
                               o.AccountSid,
                               o.MessagingServiceSid,
                               o.FromNumber,
                               o.ToNumber,
                               o.Body,
                               o.Direction,
                               o.Status,
                               o.NumSegments,
                               o.NumMedia,
                               o.SentDtm,
                               o.ErrorCode,
                               o.ErrorMessage,
                               o.Price,
                               o.PriceUnit,
                               o.Media1,
                               o.Media2,
                               o.Media3,
                               o.Media4,
                               o.Media5,
                               o.Media6,
                               o.Media7,
                               o.Media8,
                               o.Media9,
                               o.Media10,
                               Id = o.Id,
                               CommunicationThreadContactPhoneNumber = s1 == null || s1.ContactPhoneNumber == null ? "" : s1.ContactPhoneNumber.ToString(),
                               UserName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                               MessageTemplateName = s3 == null || s3.Name == null ? "" : s3.Name.ToString()
                           };

        var totalCount = await filteredTextMessages.CountAsync();

        var dbList = await textMessages.ToListAsync();
        var results = new List<GetTextMessageForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetTextMessageForViewDto()
            {
                TextMessage = new TextMessageDto
                {

                    AuthorType = o.AuthorType,
                    Purpose = o.Purpose,
                    ClientRequestId = o.ClientRequestId,
                    DispatchStatus = o.DispatchStatus,
                    ScheduleForDtm = o.ScheduleForDtm,
                    OccurredAtDtm = o.OccurredAtDtm,
                    DeliveredAtDtm = o.DeliveredAtDtm,
                    AttachmentsJson = o.AttachmentsJson,
                    DispatchError = o.DispatchError,
                    Sid = o.Sid,
                    AccountSid = o.AccountSid,
                    MessagingServiceSid = o.MessagingServiceSid,
                    FromNumber = o.FromNumber,
                    ToNumber = o.ToNumber,
                    Body = o.Body,
                    Direction = o.Direction,
                    Status = o.Status,
                    NumSegments = o.NumSegments,
                    NumMedia = o.NumMedia,
                    SentDtm = o.SentDtm,
                    ErrorCode = o.ErrorCode,
                    ErrorMessage = o.ErrorMessage,
                    Price = o.Price,
                    PriceUnit = o.PriceUnit,
                    Media1 = o.Media1,
                    Media2 = o.Media2,
                    Media3 = o.Media3,
                    Media4 = o.Media4,
                    Media5 = o.Media5,
                    Media6 = o.Media6,
                    Media7 = o.Media7,
                    Media8 = o.Media8,
                    Media9 = o.Media9,
                    Media10 = o.Media10,
                    Id = o.Id,
                },
                CommunicationThreadContactPhoneNumber = o.CommunicationThreadContactPhoneNumber,
                UserName = o.UserName,
                MessageTemplateName = o.MessageTemplateName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetTextMessageForViewDto>(
            totalCount,
            results
        );

    }

    [AbpAuthorize(AppPermissions.Pages_TextMessages_Edit)]
    public virtual async Task<GetTextMessageForEditOutput> GetTextMessageForEdit(EntityDto<Guid> input)
    {
        var textMessage = await _textMessageRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetTextMessageForEditOutput { TextMessage = ObjectMapper.Map<CreateOrEditTextMessageDto>(textMessage) };

        if (output.TextMessage.CommunicationThreadId != null)
        {
            var _lookupCommunicationThread = await _lookupCommunicationThreadRepository.FirstOrDefaultAsync((Guid)output.TextMessage.CommunicationThreadId);
            output.CommunicationThreadContactPhoneNumber = _lookupCommunicationThread?.ContactPhoneNumber.ToString();
        }

        if (output.TextMessage.SenderUserId != null)
        {
            var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.TextMessage.SenderUserId);
            output.UserName = _lookupUser?.Name.ToString();
        }

        if (output.TextMessage.MessageTemplateId != null)
        {
            var _lookupMessageTemplate = await _lookupMessageTemplateRepository.FirstOrDefaultAsync((Guid)output.TextMessage.MessageTemplateId);
            output.MessageTemplateName = _lookupMessageTemplate?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditTextMessageDto input)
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

    [AbpAuthorize(AppPermissions.Pages_TextMessages_Create)]
    protected virtual async Task Create(CreateOrEditTextMessageDto input)
    {
        var textMessage = ObjectMapper.Map<TextMessage>(input);

        if (AbpSession.TenantId != null)
        {
            textMessage.TenantId = (int?)AbpSession.TenantId;
        }

        await _textMessageRepository.InsertAsync(textMessage);

    }

    [AbpAuthorize(AppPermissions.Pages_TextMessages_Edit)]
    protected virtual async Task Update(CreateOrEditTextMessageDto input)
    {
        var textMessage = await _textMessageRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, textMessage);

    }

    [AbpAuthorize(AppPermissions.Pages_TextMessages_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _textMessageRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetTextMessagesToExcel(GetAllTextMessagesForExcelInput input)
    {

        var filteredTextMessages = (await _textMessageRepository.GetAllReadonlyAsync())
                    .Include(e => e.CommunicationThreadFk)
                    .Include(e => e.SenderUserFk)
                    .Include(e => e.MessageTemplateFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.AuthorType.Contains(input.Filter) || e.Purpose.Contains(input.Filter) || e.DispatchStatus.Contains(input.Filter) || e.AttachmentsJson.Contains(input.Filter) || e.DispatchError.Contains(input.Filter) || e.Sid.Contains(input.Filter) || e.AccountSid.Contains(input.Filter) || e.MessagingServiceSid.Contains(input.Filter) || e.FromNumber.Contains(input.Filter) || e.ToNumber.Contains(input.Filter) || e.Body.Contains(input.Filter) || e.Direction.Contains(input.Filter) || e.Status.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.PriceUnit.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.AuthorTypeFilter), e => e.AuthorType.Contains(input.AuthorTypeFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.PurposeFilter), e => e.Purpose.Contains(input.PurposeFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ClientRequestIdFilter.ToString()), e => e.ClientRequestId.ToString() == input.ClientRequestIdFilter.ToString())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DispatchStatusFilter), e => e.DispatchStatus.Contains(input.DispatchStatusFilter))
                    .WhereIf(input.MinScheduleForDtmFilter != null, e => e.ScheduleForDtm >= input.MinScheduleForDtmFilter)
                    .WhereIf(input.MaxScheduleForDtmFilter != null, e => e.ScheduleForDtm <= input.MaxScheduleForDtmFilter)
                    .WhereIf(input.MinOccurredAtDtmFilter != null, e => e.OccurredAtDtm >= input.MinOccurredAtDtmFilter)
                    .WhereIf(input.MaxOccurredAtDtmFilter != null, e => e.OccurredAtDtm <= input.MaxOccurredAtDtmFilter)
                    .WhereIf(input.MinDeliveredAtDtmFilter != null, e => e.DeliveredAtDtm >= input.MinDeliveredAtDtmFilter)
                    .WhereIf(input.MaxDeliveredAtDtmFilter != null, e => e.DeliveredAtDtm <= input.MaxDeliveredAtDtmFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.AttachmentsJsonFilter), e => e.AttachmentsJson.Contains(input.AttachmentsJsonFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DispatchErrorFilter), e => e.DispatchError.Contains(input.DispatchErrorFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.SidFilter), e => e.Sid.Contains(input.SidFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.AccountSidFilter), e => e.AccountSid.Contains(input.AccountSidFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.MessagingServiceSidFilter), e => e.MessagingServiceSid.Contains(input.MessagingServiceSidFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.FromNumberFilter), e => e.FromNumber.Contains(input.FromNumberFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ToNumberFilter), e => e.ToNumber.Contains(input.ToNumberFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.BodyFilter), e => e.Body.Contains(input.BodyFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DirectionFilter), e => e.Direction.Contains(input.DirectionFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter), e => e.Status.Contains(input.StatusFilter))
                    .WhereIf(input.MinNumSegmentsFilter != null, e => e.NumSegments >= input.MinNumSegmentsFilter)
                    .WhereIf(input.MaxNumSegmentsFilter != null, e => e.NumSegments <= input.MaxNumSegmentsFilter)
                    .WhereIf(input.MinNumMediaFilter != null, e => e.NumMedia >= input.MinNumMediaFilter)
                    .WhereIf(input.MaxNumMediaFilter != null, e => e.NumMedia <= input.MaxNumMediaFilter)
                    .WhereIf(input.MinSentDtmFilter != null, e => e.SentDtm >= input.MinSentDtmFilter)
                    .WhereIf(input.MaxSentDtmFilter != null, e => e.SentDtm <= input.MaxSentDtmFilter)
                    .WhereIf(input.MinErrorCodeFilter != null, e => e.ErrorCode >= input.MinErrorCodeFilter)
                    .WhereIf(input.MaxErrorCodeFilter != null, e => e.ErrorCode <= input.MaxErrorCodeFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                    .WhereIf(input.MinPriceFilter != null, e => e.Price >= input.MinPriceFilter)
                    .WhereIf(input.MaxPriceFilter != null, e => e.Price <= input.MaxPriceFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.PriceUnitFilter), e => e.PriceUnit.Contains(input.PriceUnitFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.CommunicationThreadContactPhoneNumberFilter), e => e.CommunicationThreadFk != null && e.CommunicationThreadFk.ContactPhoneNumber == input.CommunicationThreadContactPhoneNumberFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.SenderUserFk != null && e.SenderUserFk.Name == input.UserNameFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.MessageTemplateNameFilter), e => e.MessageTemplateFk != null && e.MessageTemplateFk.Name == input.MessageTemplateNameFilter)
                    .WhereIf(input.CommunicationThreadIdFilter.HasValue, e => e.CommunicationThreadId == input.CommunicationThreadIdFilter)
                    .WhereIf(input.SenderUserIdFilter.HasValue, e => e.SenderUserId == input.SenderUserIdFilter)
                    .WhereIf(input.MessageTemplateIdFilter.HasValue, e => e.MessageTemplateId == input.MessageTemplateIdFilter);

        var query = (from o in filteredTextMessages
                     join o1 in _lookupCommunicationThreadRepository.GetAll() on o.CommunicationThreadId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     join o2 in _lookupUserRepository.GetAll() on o.SenderUserId equals o2.Id into j2
                     from s2 in j2.DefaultIfEmpty()

                     join o3 in _lookupMessageTemplateRepository.GetAll() on o.MessageTemplateId equals o3.Id into j3
                     from s3 in j3.DefaultIfEmpty()

                     select new GetTextMessageForViewDto()
                     {
                         TextMessage = new TextMessageDto
                         {
                             AuthorType = o.AuthorType,
                             Purpose = o.Purpose,
                             ClientRequestId = o.ClientRequestId,
                             DispatchStatus = o.DispatchStatus,
                             ScheduleForDtm = o.ScheduleForDtm,
                             OccurredAtDtm = o.OccurredAtDtm,
                             DeliveredAtDtm = o.DeliveredAtDtm,
                             AttachmentsJson = o.AttachmentsJson,
                             DispatchError = o.DispatchError,
                             Sid = o.Sid,
                             AccountSid = o.AccountSid,
                             MessagingServiceSid = o.MessagingServiceSid,
                             FromNumber = o.FromNumber,
                             ToNumber = o.ToNumber,
                             Body = o.Body,
                             Direction = o.Direction,
                             Status = o.Status,
                             NumSegments = o.NumSegments,
                             NumMedia = o.NumMedia,
                             SentDtm = o.SentDtm,
                             ErrorCode = o.ErrorCode,
                             ErrorMessage = o.ErrorMessage,
                             Price = o.Price,
                             PriceUnit = o.PriceUnit,
                             CommunicationThreadId = o.CommunicationThreadId,
                             SenderUserId = o.SenderUserId,
                             MessageTemplateId = o.MessageTemplateId,
                             Media1 = o.Media1,
                             Media2 = o.Media2,
                             Media3 = o.Media3,
                             Media4 = o.Media4,
                             Media5 = o.Media5,
                             Media6 = o.Media6,
                             Media7 = o.Media7,
                             Media8 = o.Media8,
                             Media9 = o.Media9,
                             Media10 = o.Media10,
                             Id = o.Id
                         },
                         CommunicationThreadContactPhoneNumber = s1 == null || s1.ContactPhoneNumber == null ? "" : s1.ContactPhoneNumber.ToString(),
                         UserName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                         MessageTemplateName = s3 == null || s3.Name == null ? "" : s3.Name.ToString()
                     });

        var textMessageListDtos = await query.ToListAsync();

        return await _textMessagesExcelExporter.ExportToFile(textMessageListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_TextMessages)]
    public async Task<PagedResultDto<TextMessageCommunicationThreadLookupTableDto>> GetAllCommunicationThreadForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupCommunicationThreadRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.ContactPhoneNumber != null && e.ContactPhoneNumber.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var communicationThreadList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<TextMessageCommunicationThreadLookupTableDto>();
        foreach (var communicationThread in communicationThreadList)
        {
            lookupTableDtoList.Add(new TextMessageCommunicationThreadLookupTableDto
            {
                Id = communicationThread.Id.ToString(),
                DisplayName = communicationThread.ContactPhoneNumber.ToString()
            });
        }

        return new PagedResultDto<TextMessageCommunicationThreadLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_TextMessages)]
    public async Task<PagedResultDto<TextMessageUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupUserRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var userList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<TextMessageUserLookupTableDto>();
        foreach (var user in userList)
        {
            lookupTableDtoList.Add(new TextMessageUserLookupTableDto
            {
                Id = user.Id,
                DisplayName = user.Name.ToString()
            });
        }

        return new PagedResultDto<TextMessageUserLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_TextMessages)]
    public async Task<PagedResultDto<TextMessageMessageTemplateLookupTableDto>> GetAllMessageTemplateForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupMessageTemplateRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var messageTemplateList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<TextMessageMessageTemplateLookupTableDto>();
        foreach (var messageTemplate in messageTemplateList)
        {
            lookupTableDtoList.Add(new TextMessageMessageTemplateLookupTableDto
            {
                Id = messageTemplate.Id.ToString(),
                DisplayName = messageTemplate.Name.ToString()
            });
        }

        return new PagedResultDto<TextMessageMessageTemplateLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetTextMessageExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<TextMessageDto>());
    }

}