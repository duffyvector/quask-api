using vectorapp.Configuration;
using vectorapp.Configuration.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditAssetRepoDtoToAssetRepoMapper : MapperBase<CreateOrEditAssetRepoDto, AssetRepo>
{
    public override partial AssetRepo Map(CreateOrEditAssetRepoDto source);
    public override partial void Map(CreateOrEditAssetRepoDto source, AssetRepo destination);
}

[Mapper]
public partial class AssetRepoToCreateOrEditAssetRepoDtoMapper : MapperBase<AssetRepo, CreateOrEditAssetRepoDto>
{
    public override partial CreateOrEditAssetRepoDto Map(AssetRepo source);
    public override partial void Map(AssetRepo source, CreateOrEditAssetRepoDto destination);
}

[Mapper]
public partial class AssetRepoToAssetRepoDtoMapper : MapperBase<AssetRepo, AssetRepoDto>
{
    public override partial AssetRepoDto Map(AssetRepo source);
    public override partial void Map(AssetRepo source, AssetRepoDto destination);
}

