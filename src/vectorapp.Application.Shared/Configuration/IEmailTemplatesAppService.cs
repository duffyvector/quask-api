using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IEmailTemplatesAppService : IApplicationService
{
    Task<PagedResultDto<GetEmailTemplateForViewDto>> GetAll(GetAllEmailTemplatesInput input);

    Task<GetEmailTemplateForViewDto> GetEmailTemplateForView(EntityDto<Guid> input);

    Task<GetEmailTemplateForEditOutput> GetEmailTemplateForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditEmailTemplateDto input);

    Task Delete(EntityDto<Guid> input);

}