using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditOpportunityDtoToOpportunityMapper : MapperBase<CreateOrEditOpportunityDto, Opportunity>
{
    public override partial Opportunity Map(CreateOrEditOpportunityDto source);
    public override partial void Map(CreateOrEditOpportunityDto source, Opportunity destination);
}

[Mapper]
public partial class OpportunityToCreateOrEditOpportunityDtoMapper : MapperBase<Opportunity, CreateOrEditOpportunityDto>
{
    public override partial CreateOrEditOpportunityDto Map(Opportunity source);
    public override partial void Map(Opportunity source, CreateOrEditOpportunityDto destination);
}

[Mapper]
public partial class OpportunityToOpportunityDtoMapper : MapperBase<Opportunity, OpportunityDto>
{
    public override partial OpportunityDto Map(Opportunity source);
    public override partial void Map(Opportunity source, OpportunityDto destination);
}

