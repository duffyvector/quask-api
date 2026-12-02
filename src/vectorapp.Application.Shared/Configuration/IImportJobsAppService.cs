using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IImportJobsAppService : IApplicationService
{
    Task<PagedResultDto<GetImportJobForViewDto>> GetAll(GetAllImportJobsInput input);

    Task<GetImportJobForViewDto> GetImportJobForView(EntityDto<Guid> input);

    Task<GetImportJobForEditOutput> GetImportJobForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditImportJobDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<ImportJobImportTemplateLookupTableDto>> GetAllImportTemplateForLookupTable(GetAllForLookupTableInput input);

    Task ExecuteImportJobAsync(Guid importJobId);

}