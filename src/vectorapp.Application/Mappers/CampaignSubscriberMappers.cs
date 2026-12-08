using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditCampaignSubscriberDtoToCampaignSubscriberMapper : MapperBase<CreateOrEditCampaignSubscriberDto, CampaignSubscriber>
{
    public override partial CampaignSubscriber Map(CreateOrEditCampaignSubscriberDto source);
    public override partial void Map(CreateOrEditCampaignSubscriberDto source, CampaignSubscriber destination);
}

[Mapper]
public partial class CampaignSubscriberToCreateOrEditCampaignSubscriberDtoMapper : MapperBase<CampaignSubscriber, CreateOrEditCampaignSubscriberDto>
{
    public override partial CreateOrEditCampaignSubscriberDto Map(CampaignSubscriber source);
    public override partial void Map(CampaignSubscriber source, CreateOrEditCampaignSubscriberDto destination);
}

[Mapper]
public partial class CampaignSubscriberToCampaignSubscriberDtoMapper : MapperBase<CampaignSubscriber, CampaignSubscriberDto>
{
    public override partial CampaignSubscriberDto Map(CampaignSubscriber source);
    public override partial void Map(CampaignSubscriber source, CampaignSubscriberDto destination);
}

