using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface IOpportunitiesAppService : IApplicationService 
{
    Task<PagedResultDto<GetOpportunityForViewDto>> GetAll(GetAllOpportunitiesInput input);

        Task<GetOpportunityForViewDto> GetOpportunityForView(EntityDto<Guid> input);

    Task<GetOpportunityForEditOutput> GetOpportunityForEdit(EntityDto<Guid> input);
    
    Task<List<string>> GetOpportunityExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditOpportunityDto input);

    Task Delete(EntityDto<Guid> input);

    Task<List<OpportunityStatusCountDto>> GetOppStatusCounts();

    

    

    

    

    

    

    

    Task<FileDto> GetOpportunitiesToExcel(GetAllOpportunitiesForExcelInput input);

		
    
    
		Task<PagedResultDto<OpportunityProductCategoryLookupTableDto>> GetAllProductCategoryForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<OpportunityUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<OpportunityOpportunitySourceLookupTableDto>> GetAllOpportunitySourceForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<OpportunityProductCategoryLookupTableDto> CreateProductCategoryForLookup(CreateProductCategoryForLookupInput input);
		
		Task<OpportunityOpportunitySourceLookupTableDto> CreateOpportunitySourceForLookup(CreateOpportunitySourceForLookupInput input);
		
    
    

    
}
