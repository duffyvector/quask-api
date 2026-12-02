using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface IContactsAppService : IApplicationService
{
    Task<PagedResultDto<GetContactForViewDto>> GetAll(GetAllContactsInput input);

    Task<GetContactForViewDto> GetContactForView(EntityDto<Guid> input);

    Task<GetContactForEditOutput> GetContactForEdit(EntityDto<Guid> input);

    Task<ContactMetricsDto> GetContactMetrics(EntityDto<Guid> input);

    Task<List<string>> GetContactExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditContactDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetContactsToExcel(GetAllContactsForExcelInput input);

    Task<PagedResultDto<ContactUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);

}