using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface ITemplateColumnDefinitionsAppService : IApplicationService
{
    Task<PagedResultDto<GetTemplateColumnDefinitionForViewDto>> GetAll(GetAllTemplateColumnDefinitionsInput input);

    Task<GetTemplateColumnDefinitionForViewDto> GetTemplateColumnDefinitionForView(EntityDto<Guid> input);

    Task<GetTemplateColumnDefinitionForEditOutput> GetTemplateColumnDefinitionForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditTemplateColumnDefinitionDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<TemplateColumnDefinitionImportTemplateLookupTableDto>> GetAllImportTemplateForLookupTable(GetAllForLookupTableInput input);

}