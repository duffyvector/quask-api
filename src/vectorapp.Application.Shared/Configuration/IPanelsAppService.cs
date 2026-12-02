using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IPanelsAppService : IApplicationService
{
    Task<PagedResultDto<GetPanelForViewDto>> GetAll(GetAllPanelsInput input);

    Task<GetPanelForViewDto> GetPanelForView(EntityDto<Guid> input);

    Task<GetPanelForEditOutput> GetPanelForEdit(EntityDto<Guid> input);

    Task<EntityDto<Guid>> CreateOrEdit(CreateOrEditPanelDto input);

    /// <summary>
    /// Deep-clones a panel, each linked panel prompt, and each underlying prompt (new prompt rows so edits are independent).
    /// </summary>
    Task<EntityDto<Guid>> ClonePanel(EntityDto<Guid> input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<PanelDashboardLookupTableDto>> GetAllDashboardForLookupTable(GetAllForLookupTableInput input);

    Task<PanelDashboardLookupTableDto> GetDashboardForPanelLookup(EntityDto<Guid> input);

}