using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IEmailQueuesAppService : IApplicationService
{
    Task<PagedResultDto<GetEmailQueueForViewDto>> GetAll(GetAllEmailQueuesInput input);

    Task<GetEmailQueueForViewDto> GetEmailQueueForView(EntityDto<Guid> input);

    Task<GetEmailQueueForEditOutput> GetEmailQueueForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditEmailQueueDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<EmailQueueEmailTemplateLookupTableDto>> GetAllEmailTemplateForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<EmailQueueExportJobLookupTableDto>> GetAllExportJobForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<EmailQueueDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input);

    Task<PagedResultDto<EmailQueueConnectionLookupTableDto>> GetAllConnectionForLookupTable(GetAllForLookupTableInput input);

}