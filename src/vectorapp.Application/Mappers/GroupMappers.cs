using vectorapp.Configuration;
using vectorapp.Configuration.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditGroupDtoToGroupMapper : MapperBase<CreateOrEditGroupDto, Group>
{
    public override partial Group Map(CreateOrEditGroupDto source);
    public override partial void Map(CreateOrEditGroupDto source, Group destination);
}

[Mapper]
public partial class GroupToCreateOrEditGroupDtoMapper : MapperBase<Group, CreateOrEditGroupDto>
{
    public override partial CreateOrEditGroupDto Map(Group source);
    public override partial void Map(Group source, CreateOrEditGroupDto destination);
}

[Mapper]
public partial class GroupToGroupDtoMapper : MapperBase<Group, GroupDto>
{
    public override partial GroupDto Map(Group source);
    public override partial void Map(Group source, GroupDto destination);
}

