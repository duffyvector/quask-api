using vectorapp.Configuration;
using vectorapp.Configuration.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditGroupMemberDtoToGroupMemberMapper : MapperBase<CreateOrEditGroupMemberDto, GroupMember>
{
    public override partial GroupMember Map(CreateOrEditGroupMemberDto source);
    public override partial void Map(CreateOrEditGroupMemberDto source, GroupMember destination);
}

[Mapper]
public partial class GroupMemberToCreateOrEditGroupMemberDtoMapper : MapperBase<GroupMember, CreateOrEditGroupMemberDto>
{
    public override partial CreateOrEditGroupMemberDto Map(GroupMember source);
    public override partial void Map(GroupMember source, CreateOrEditGroupMemberDto destination);
}

[Mapper]
public partial class GroupMemberToGroupMemberDtoMapper : MapperBase<GroupMember, GroupMemberDto>
{
    public override partial GroupMemberDto Map(GroupMember source);
    public override partial void Map(GroupMember source, GroupMemberDto destination);
}

