using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Chat;

public interface IChatSessionsAppService : IApplicationService
{
    Task<PagedResultDto<GetChatSessionForViewDto>> GetAll(GetAllChatSessionsInput input);

    Task<GetChatSessionForViewDto> GetChatSessionForView(EntityDto<Guid> input);

    Task<GetChatSessionForEditOutput> GetChatSessionForEdit(EntityDto<Guid> input);

    Task<List<string>> GetChatSessionExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditChatSessionDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetChatSessionsToExcel(GetAllChatSessionsForExcelInput input);

    Task<PagedResultDto<ChatSessionDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<ChatSessionContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);

}