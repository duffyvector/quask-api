using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IExportJobExecutionsAppService : IApplicationService
{
    Task<PagedResultDto<GetExportJobExecutionForViewDto>> GetAll(GetAllExportJobExecutionsInput input);

    Task<GetExportJobExecutionForViewDto> GetExportJobExecutionForView(EntityDto<Guid> input);

    Task<GetExportJobExecutionForEditOutput> GetExportJobExecutionForEdit(EntityDto<Guid> input);

    Task<List<string>> GetExportJobExecutionExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditExportJobExecutionDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetExportJobExecutionsToExcel(GetAllExportJobExecutionsForExcelInput input);

    Task<PagedResultDto<ExportJobExecutionExportJobLookupTableDto>> GetAllExportJobForLookupTable(GetAllForLookupTableInput input);

}