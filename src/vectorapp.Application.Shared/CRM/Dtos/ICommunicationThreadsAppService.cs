using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm.Dtos;

public interface ICommunicationThreadsAppService : IApplicationService
{
    Task<PagedResultDto<GetCommunicationThreadForViewDto>> GetAll(GetAllCommunicationThreadsInput input);

    Task<GetCommunicationThreadForViewDto> GetCommunicationThreadForView(EntityDto<Guid> input);

    Task<GetCommunicationThreadForEditOutput> GetCommunicationThreadForEdit(EntityDto<Guid> input);

    Task<List<string>> GetCommunicationThreadExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditCommunicationThreadDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetCommunicationThreadsToExcel(GetAllCommunicationThreadsForExcelInput input);

    Task<PagedResultDto<CommunicationThreadMessageTemplateLookupTableDto>> GetAllMessageTemplateForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<CommunicationThreadContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<CommunicationThreadContactInformationLookupTableDto>> GetAllContactInformationForLookupTable(GetAllForLookupTableInput input);

}