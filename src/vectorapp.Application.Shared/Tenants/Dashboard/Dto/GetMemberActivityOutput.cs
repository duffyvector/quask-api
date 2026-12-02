using System.Collections.Generic;

namespace vectorapp.Tenants.Dashboard.Dto;

public class GetMemberActivityOutput
{
    public GetMemberActivityOutput(List<MemberActivity> memberActivities)
    {
        MemberActivities = memberActivities;
    }

    public List<MemberActivity> MemberActivities { get; set; }


}

