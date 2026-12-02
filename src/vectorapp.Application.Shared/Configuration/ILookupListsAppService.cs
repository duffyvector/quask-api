using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface ILookupListsAppService : IApplicationService
{
    Task<PagedResultDto<GetLookupListForViewDto>> GetAll(GetAllLookupListsInput input);

    Task<GetLookupListForEditOutput> GetLookupListForEdit(EntityDto<Guid> input);

    Task<List<string>> GetLookupListExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditLookupListDto input);

    Task Delete(EntityDto<Guid> input);

    Task<GetLookupListRemovedValuesUsageOutput> GetRemovedValuesUsage(GetLookupListRemovedValuesUsageInput input);

    Task<FileDto> GetLookupListsToExcel(GetAllLookupListsForExcelInput input);

}