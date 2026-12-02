using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Product.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Product;

public interface IProductCategoriesAppService : IApplicationService 
{
    Task<PagedResultDto<GetProductCategoryForViewDto>> GetAll(GetAllProductCategoriesInput input);

    Task<ListResultDto<ProductCategoryDto>> GetHierarchy();

    Task<GetProductCategoryForEditOutput> GetProductCategoryForEdit(EntityDto<long> input);
    
    

    Task CreateOrEdit(CreateOrEditProductCategoryDto input);

    Task MoveProductCategory(MoveProductCategoryInput input);

    Task Delete(EntityDto<long> input);

    

    

    

    

    

    

    

    
    
    
    
    
    
    

    
}
