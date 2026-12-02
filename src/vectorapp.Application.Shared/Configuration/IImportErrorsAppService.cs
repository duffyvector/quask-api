using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IImportErrorsAppService : IApplicationService
{
    Task<PagedResultDto<GetImportErrorForViewDto>> GetAll(GetAllImportErrorsInput input);

    Task<GetImportErrorForViewDto> GetImportErrorForView(EntityDto<Guid> input);

    Task<GetImportErrorForEditOutput> GetImportErrorForEdit(EntityDto<Guid> input);

    Task<List<string>> GetImportErrorExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditImportErrorDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetImportErrorsToExcel(GetAllImportErrorsForExcelInput input);

    Task<PagedResultDto<ImportErrorImportJobLookupTableDto>> GetAllImportJobForLookupTable(GetAllForLookupTableInput input);

}