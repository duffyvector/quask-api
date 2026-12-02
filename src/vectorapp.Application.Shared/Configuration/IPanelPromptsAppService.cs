using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IPanelPromptsAppService : IApplicationService
{
    Task<PagedResultDto<GetPanelPromptForViewDto>> GetAll(GetAllPanelPromptsInput input);

    Task<GetPanelPromptForViewDto> GetPanelPromptForView(EntityDto<Guid> input);

    Task<GetPanelPromptForEditOutput> GetPanelPromptForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditPanelPromptDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<PanelPromptPromptLookupTableDto>> GetAllPromptForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<PanelPromptPanelLookupTableDto>> GetAllPanelForLookupTable(GetAllForLookupTableInput input);

}