using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Authorization.Permissions.Dto;

namespace vectorapp.Authorization.Permissions;

public interface IPermissionAppService : IApplicationService
{
    ListResultDto<FlatPermissionWithLevelDto> GetAllPermissions();
}

