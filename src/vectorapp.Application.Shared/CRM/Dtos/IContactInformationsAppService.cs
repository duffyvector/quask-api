using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm.Dtos;

public interface IContactInformationsAppService : IApplicationService
{
    Task<PagedResultDto<GetContactInformationForViewDto>> GetAll(GetAllContactInformationsInput input);

    Task<GetContactInformationForEditOutput> GetContactInformationForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditContactInformationDto input);

    Task Delete(EntityDto<Guid> input);

    Task<PagedResultDto<ContactInformationContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);

}