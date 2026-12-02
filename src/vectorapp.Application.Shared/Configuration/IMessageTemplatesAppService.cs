using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IMessageTemplatesAppService : IApplicationService
{
    Task<PagedResultDto<GetMessageTemplateForViewDto>> GetAll(GetAllMessageTemplatesInput input);

    Task<GetMessageTemplateForEditOutput> GetMessageTemplateForEdit(EntityDto<Guid> input);

    Task<List<string>> GetMessageTemplateExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditMessageTemplateDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetMessageTemplatesToExcel(GetAllMessageTemplatesForExcelInput input);

}