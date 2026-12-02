using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Dynamic.Dtos;

namespace vectorapp.Dynamic;

public interface IEntityFieldOverridesAppService : IApplicationService
{
    Task<PagedResultDto<GetEntityFieldOverrideForViewDto>> GetAll(GetAllEntityFieldOverridesInput input);

    Task<GetEntityFieldOverrideForEditOutput> GetEntityFieldOverrideForEdit(EntityDto<Guid> input);

    Task CreateOrEdit(CreateOrEditEntityFieldOverrideDto input);

    Task Delete(EntityDto<Guid> input);
}
