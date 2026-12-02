using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;

namespace vectorapp.crm.Dtos;

public interface IContactEditorAppService : IApplicationService
{
    Task<List<CreateOrEditContactInformationDto>> GetContactInformation(EntityDto<Guid> input);
    Task Save(SaveContactDetailsInput input);
}
