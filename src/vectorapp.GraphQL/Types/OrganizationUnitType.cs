using GraphQL.Types;
using vectorapp.Dto;

namespace vectorapp.Types;

public class OrganizationUnitType : ObjectGraphType<OrganizationUnitDto>
{
    public OrganizationUnitType()
    {
        Name = "OrganizationUnitType";

        Field(x => x.Id);
        Field(x => x.Code);
        Field(x => x.DisplayName);
        Field(x => x.TenantId, nullable: true);
    }
}

