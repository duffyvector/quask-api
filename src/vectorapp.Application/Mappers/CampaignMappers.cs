using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditCampaignDtoToCampaignMapper : MapperBase<CreateOrEditCampaignDto, Campaign>
{
    public override partial Campaign Map(CreateOrEditCampaignDto source);
    public override partial void Map(CreateOrEditCampaignDto source, Campaign destination);
}

[Mapper]
public partial class CampaignToCreateOrEditCampaignDtoMapper : MapperBase<Campaign, CreateOrEditCampaignDto>
{
    public override partial CreateOrEditCampaignDto Map(Campaign source);
    public override partial void Map(Campaign source, CreateOrEditCampaignDto destination);
}

[Mapper]
public partial class CampaignToCampaignDtoMapper : MapperBase<Campaign, CampaignDto>
{
    public override partial CampaignDto Map(Campaign source);
    public override partial void Map(Campaign source, CampaignDto destination);
}

