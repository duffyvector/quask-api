using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IHTMLTemplatesAppService : IApplicationService
{
    Task<PagedResultDto<GetHTMLTemplateForViewDto>> GetAll(GetAllHTMLTemplatesInput input);

    Task<GetHTMLTemplateForEditOutput> GetHTMLTemplateForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditHTMLTemplateDto input);

    Task Delete(EntityDto<Guid> input);

    Task<List<HTMLTemplateAssetImageDto>> GetAssetImages();

    Task<PagedResultDto<HTMLTemplateExportJobLookupTableDto>> GetAllExportJobForLookupTable(GetAllForLookupTableInput input);

}