using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IImportTemplatesAppService : IApplicationService
{
    Task<PagedResultDto<GetImportTemplateForViewDto>> GetAll(GetAllImportTemplatesInput input);

    Task<GetImportTemplateForViewDto> GetImportTemplateForView(EntityDto<Guid> input);

    Task<GetImportTemplateForEditOutput> GetImportTemplateForEdit(EntityDto<Guid> input);

    Task<List<string>> GetImportTemplateExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditImportTemplateDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetImportTemplatesToExcel(GetAllImportTemplatesForExcelInput input);

    Task<Guid> CreateDatasetFromImportTemplateAsync(Guid importTemplateId);

}
