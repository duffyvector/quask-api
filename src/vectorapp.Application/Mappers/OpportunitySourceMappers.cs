using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditOpportunitySourceDtoToOpportunitySourceMapper : MapperBase<CreateOrEditOpportunitySourceDto, OpportunitySource>
{
    public override partial OpportunitySource Map(CreateOrEditOpportunitySourceDto source);
    public override partial void Map(CreateOrEditOpportunitySourceDto source, OpportunitySource destination);
}

[Mapper]
public partial class OpportunitySourceToCreateOrEditOpportunitySourceDtoMapper : MapperBase<OpportunitySource, CreateOrEditOpportunitySourceDto>
{
    public override partial CreateOrEditOpportunitySourceDto Map(OpportunitySource source);
    public override partial void Map(OpportunitySource source, CreateOrEditOpportunitySourceDto destination);
}

[Mapper]
public partial class OpportunitySourceToOpportunitySourceDtoMapper : MapperBase<OpportunitySource, OpportunitySourceDto>
{
    public override partial OpportunitySourceDto Map(OpportunitySource source);
    public override partial void Map(OpportunitySource source, OpportunitySourceDto destination);
}

