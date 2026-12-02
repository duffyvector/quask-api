using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IImportColumnMappingsAppService : IApplicationService
{
    Task<PagedResultDto<GetImportColumnMappingForViewDto>> GetAll(GetAllImportColumnMappingsInput input);

    Task<GetImportColumnMappingForViewDto> GetImportColumnMappingForView(EntityDto<Guid> input);

    Task<GetImportColumnMappingForEditOutput> GetImportColumnMappingForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditImportColumnMappingDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<ImportColumnMappingImportJobLookupTableDto>> GetAllImportJobForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<ImportColumnMappingTemplateColumnDefinitionLookupTableDto>> GetAllTemplateColumnDefinitionForLookupTable(GetAllForLookupTableInput input);

}