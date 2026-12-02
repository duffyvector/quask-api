using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IPromptsAppService : IApplicationService
{
    Task<PagedResultDto<GetPromptForViewDto>> GetAll(GetAllPromptsInput input);

    Task<GetPromptForViewDto> GetPromptForView(EntityDto<Guid> input);

    Task<GetPromptForEditOutput> GetPromptForEdit(EntityDto<Guid> input);

    Task<List<string>> GetPromptExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditPromptDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetPromptsToExcel(GetAllPromptsForExcelInput input);

    Task<PagedResultDto<PromptDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input);

}