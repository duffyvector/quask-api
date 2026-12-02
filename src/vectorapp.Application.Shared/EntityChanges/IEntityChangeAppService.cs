using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.EntityChanges.Dto;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace vectorapp.EntityChanges;

public interface IEntityChangeAppService : IApplicationService
{
    Task<ListResultDto<EntityAndPropertyChangeListDto>> GetEntityChangesByEntity(GetEntityChangesByEntityInput input);
}

