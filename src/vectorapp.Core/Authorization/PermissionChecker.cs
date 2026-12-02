using Abp.Authorization;
using vectorapp.Authorization.Roles;
using vectorapp.Authorization.Users;

namespace vectorapp.Authorization;

public class PermissionChecker : PermissionChecker<Role, User>
{
    public PermissionChecker(UserManager userManager)
        : base(userManager)
    {

    }
}

