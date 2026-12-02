using System.Collections.Generic;

namespace vectorapp.Authorization.Roles.Dto;

public class GetRolesInput
{
    public List<string> Permissions { get; set; }
}

