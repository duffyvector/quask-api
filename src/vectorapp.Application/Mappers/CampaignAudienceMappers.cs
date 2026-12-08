using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditCampaignAudienceDtoToCampaignAudienceMapper : MapperBase<CreateOrEditCampaignAudienceDto, CampaignAudience>
{
    public override partial CampaignAudience Map(CreateOrEditCampaignAudienceDto source);
    public override partial void Map(CreateOrEditCampaignAudienceDto source, CampaignAudience destination);
}

[Mapper]
public partial class CampaignAudienceToCreateOrEditCampaignAudienceDtoMapper : MapperBase<CampaignAudience, CreateOrEditCampaignAudienceDto>
{
    public override partial CreateOrEditCampaignAudienceDto Map(CampaignAudience source);
    public override partial void Map(CampaignAudience source, CreateOrEditCampaignAudienceDto destination);
}

[Mapper]
public partial class CampaignAudienceToCampaignAudienceDtoMapper : MapperBase<CampaignAudience, CampaignAudienceDto>
{
    public override partial CampaignAudienceDto Map(CampaignAudience source);
    public override partial void Map(CampaignAudience source, CampaignAudienceDto destination);
}

