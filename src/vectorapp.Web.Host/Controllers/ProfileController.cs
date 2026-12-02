using Abp.AspNetCore.Mvc.Authorization;
using vectorapp.Authorization.Users.Profile;
using vectorapp.Storage;

namespace vectorapp.Web.Controllers;

[AbpMvcAuthorize]
public class ProfileController : ProfileControllerBase
{
    public ProfileController(
        ITempFileCacheManager tempFileCacheManager,
        IProfileAppService profileAppService) :
        base(tempFileCacheManager, profileAppService)
    {
    }
}

