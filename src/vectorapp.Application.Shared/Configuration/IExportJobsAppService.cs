using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IExportJobsAppService : IApplicationService
{
    Task<PagedResultDto<GetExportJobForViewDto>> GetAll(GetAllExportJobsInput input);

    Task<GetExportJobForViewDto> GetExportJobForView(EntityDto<Guid> input);

    Task<GetExportJobForEditOutput> GetExportJobForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditExportJobDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<ExportJobConnectionLookupTableDto>> GetAllConnectionForLookupTable(GetAllForLookupTableInput input);

    Task ExecuteExportJobAsync(Guid exportJobId);

    /// <summary>
    /// Gets the list of supported date range schedules for export jobs.
    /// Used to populate UI dropdown lists for schedule selection.
    /// </summary>
    Task<List<ScheduleDescriptionDto>> GetSupportedSchedules();

}