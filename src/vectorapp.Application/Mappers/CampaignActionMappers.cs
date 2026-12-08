using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditCampaignActionDtoToCampaignActionMapper : MapperBase<CreateOrEditCampaignActionDto, CampaignAction>
{
    public override partial CampaignAction Map(CreateOrEditCampaignActionDto source);
    public override partial void Map(CreateOrEditCampaignActionDto source, CampaignAction destination);
}

[Mapper]
public partial class CampaignActionToCreateOrEditCampaignActionDtoMapper : MapperBase<CampaignAction, CreateOrEditCampaignActionDto>
{
    public override partial CreateOrEditCampaignActionDto Map(CampaignAction source);
    public override partial void Map(CampaignAction source, CreateOrEditCampaignActionDto destination);
}

[Mapper]
public partial class CampaignActionToCampaignActionDtoMapper : MapperBase<CampaignAction, CampaignActionDto>
{
    public override partial CampaignActionDto Map(CampaignAction source);
    public override partial void Map(CampaignAction source, CampaignActionDto destination);
}

