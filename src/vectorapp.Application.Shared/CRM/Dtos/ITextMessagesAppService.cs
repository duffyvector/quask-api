using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm.Dtos;

public interface ITextMessagesAppService : IApplicationService
{
    Task<PagedResultDto<GetTextMessageForViewDto>> GetAll(GetAllTextMessagesInput input);

    Task<GetTextMessageForEditOutput> GetTextMessageForEdit(EntityDto<Guid> input);

    Task<List<string>> GetTextMessageExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditTextMessageDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetTextMessagesToExcel(GetAllTextMessagesForExcelInput input);

    Task<PagedResultDto<TextMessageCommunicationThreadLookupTableDto>> GetAllCommunicationThreadForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<TextMessageUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<TextMessageMessageTemplateLookupTableDto>> GetAllMessageTemplateForLookupTable(GetAllForLookupTableInput input);

}