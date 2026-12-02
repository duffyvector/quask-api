using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Chat;

public interface IChatMessagesAppService : IApplicationService
{
    Task<PagedResultDto<GetChatMessageForViewDto>> GetAll(GetAllChatMessagesInput input);

    Task<GetChatMessageForViewDto> GetChatMessageForView(EntityDto<Guid> input);

    Task<GetChatMessageForEditOutput> GetChatMessageForEdit(EntityDto<Guid> input);

    Task<List<string>> GetChatMessageExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditChatMessageDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetChatMessagesToExcel(GetAllChatMessagesForExcelInput input);

    Task<PagedResultDto<ChatMessageChatSessionLookupTableDto>> GetAllChatSessionForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<ChatMessageDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input);

}