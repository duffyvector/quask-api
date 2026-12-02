


using System;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Product.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using vectorapp.ReferenceData;

namespace vectorapp.Product;

[AbpAuthorize(AppPermissions.Pages_Administration_ProductCategories)]
public class ProductCategoriesAppService(
					
                IRepository<ProductCategory, long> productCategoryRepository,
                IReferenceDataCacheManager referenceDataCacheManager
            
					
					
					
                )
             : vectorappAppServiceBase, IProductCategoriesAppService
{
     
				private readonly IRepository<ProductCategory, long> _productCategoryRepository = productCategoryRepository;
                private readonly IReferenceDataCacheManager _referenceDataCacheManager = referenceDataCacheManager;

				
				
				
            

     public virtual async Task<PagedResultDto<GetProductCategoryForViewDto>> GetAll(GetAllProductCategoriesInput input)
     {
        var filteredProductCategories = ApplyFilters(_productCategoryRepository.GetAll(), input);

        var productCategories = from o in filteredProductCategories
            select new
            {
              
                                o.Name,
                                o.Code,
                                o.ParentId,
              Id = o.Id
            };

        var pagedAndFilteredProductCategories = productCategories
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredProductCategories.CountAsync();

        var dbList = await pagedAndFilteredProductCategories.ToListAsync();
        var results = new List<GetProductCategoryForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetProductCategoryForViewDto()
            {
                ProductCategory = new ProductCategoryDto
                {
                   
                                Name = o.Name,
                                Code = o.Code,
                                ParentId = o.ParentId,
                    Id = o.Id,
                }
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetProductCategoryForViewDto>(
            totalCount,
            results
        );
        
     }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_ProductCategories_Edit)]
     public virtual async Task<GetProductCategoryForEditOutput> GetProductCategoryForEdit(EntityDto<long> input)
     {
        var productCategory = await _productCategoryRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetProductCategoryForEditOutput {ProductCategory = ObjectMapper.Map<CreateOrEditProductCategoryDto>(productCategory)};
        
        
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditProductCategoryDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ProductCategories_Create)]
     protected virtual async Task Create(CreateOrEditProductCategoryDto input)
     {
        if (input.ParentId.HasValue)
        {
            var parentExists = await _productCategoryRepository.GetAll().AnyAsync(x => x.Id == input.ParentId.Value);
            if (!parentExists)
            {
                throw new UserFriendlyException("Parent category was not found.");
            }
        }

        var productCategory = ObjectMapper.Map<ProductCategory>(input);
        productCategory.Code = string.Empty;

        
			if (AbpSession.TenantId != null)
			{
				productCategory.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _productCategoryRepository.InsertAsync(productCategory);
        await CurrentUnitOfWork.SaveChangesAsync();

        productCategory.Code = await BuildCodeAsync(productCategory.Id, productCategory.ParentId);
        await _productCategoryRepository.UpdateAsync(productCategory);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ProductCategories_Edit)]
     protected virtual async Task Update(CreateOrEditProductCategoryDto input)
     {
        var productCategory = await _productCategoryRepository.FirstOrDefaultAsync((long)input.Id);

        if (productCategory == null)
        {
            throw new UserFriendlyException("Category was not found.");
        }

        if (input.ParentId != productCategory.ParentId)
        {
            throw new UserFriendlyException("Parent changes must be done via MoveProductCategory.");
        }

        productCategory.Name = input.Name;
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ProductCategories_Edit)]
     public virtual async Task MoveProductCategory(MoveProductCategoryInput input)
     {
        var allCategories = await _productCategoryRepository.GetAllListAsync();
        var categoryById = allCategories.ToDictionary(x => x.Id);

        if (!categoryById.TryGetValue(input.Id, out var category))
        {
            throw new UserFriendlyException("Category was not found.");
        }

        if (input.NewParentId == input.Id)
        {
            throw new UserFriendlyException("A category cannot be its own parent.");
        }

        if (input.NewParentId.HasValue)
        {
            if (!categoryById.ContainsKey(input.NewParentId.Value))
            {
                throw new UserFriendlyException("Parent category was not found.");
            }

            var descendantIds = GetDescendantIds(category.Id, allCategories);
            if (descendantIds.Contains(input.NewParentId.Value))
            {
                throw new UserFriendlyException("A category cannot be moved under one of its descendants.");
            }
        }

        category.ParentId = input.NewParentId;

        var childrenByParentId = allCategories
            .Where(x => x.ParentId.HasValue)
            .GroupBy(x => x.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var affected = new List<ProductCategory>();
        UpdateCodeRecursive(category, childrenByParentId, categoryById, affected);

        foreach (var item in affected)
        {
            await _productCategoryRepository.UpdateAsync(item);
        }

        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ProductCategories_Delete)]
      public virtual async Task Delete(EntityDto<long> input)
      {
         await _productCategoryRepository.DeleteAsync(input.Id);
         await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
      }

     public virtual async Task<ListResultDto<ProductCategoryDto>> GetHierarchy()
     {
        var categories = await _productCategoryRepository
            .GetAll()
            .OrderBy(x => x.Code)
            .Select(x => new ProductCategoryDto
            {
                Id = x.Id,
                Name = x.Name,
                Code = x.Code,
                ParentId = x.ParentId
            })
            .ToListAsync();

        return new ListResultDto<ProductCategoryDto>(categories);
     }

      

      

      

      

      

      

       

      
      private IQueryable<ProductCategory> ApplyFilters(IQueryable<ProductCategory> query, GetAllProductCategoriesInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.Code.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CodeFilter),  e => e.Code.Contains(input.CodeFilter))
						.WhereIf(input.MinParentIdFilter != null, e => e.ParentId >= input.MinParentIdFilter)
						.WhereIf(input.MaxParentIdFilter != null, e => e.ParentId <= input.MaxParentIdFilter);
      }

      private async Task<string> BuildCodeAsync(long id, long? parentId)
      {
          var segment = id.ToString("D8", CultureInfo.InvariantCulture);
          if (!parentId.HasValue)
          {
              return segment;
          }

          var parent = await _productCategoryRepository.FirstOrDefaultAsync(parentId.Value);
          if (parent == null)
          {
              throw new UserFriendlyException("Parent category was not found.");
          }

          var code = string.IsNullOrWhiteSpace(parent.Code)
              ? segment
              : $"{parent.Code}.{segment}";

          if (code.Length > ProductCategoryConsts.MaxCodeLength)
          {
              throw new UserFriendlyException("Category hierarchy is too deep.");
          }

          return code;
      }

      private HashSet<long> GetDescendantIds(long id, List<ProductCategory> allCategories)
      {
          var descendants = new HashSet<long>();
          var childrenByParentId = allCategories
              .Where(x => x.ParentId.HasValue)
              .GroupBy(x => x.ParentId!.Value)
              .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

          var queue = new Queue<long>();
          queue.Enqueue(id);

          while (queue.Count > 0)
          {
              var current = queue.Dequeue();
              if (!childrenByParentId.TryGetValue(current, out var children))
              {
                  continue;
              }

              foreach (var childId in children)
              {
                  if (descendants.Add(childId))
                  {
                      queue.Enqueue(childId);
                  }
              }
          }

          return descendants;
      }

      private void UpdateCodeRecursive(
          ProductCategory category,
          Dictionary<long, List<ProductCategory>> childrenByParentId,
          Dictionary<long, ProductCategory> categoryById,
          List<ProductCategory> affected)
      {
          category.Code = BuildCodeInMemory(category, categoryById);
          affected.Add(category);

          if (!childrenByParentId.TryGetValue(category.Id, out var children))
          {
              return;
          }

          foreach (var child in children)
          {
              UpdateCodeRecursive(child, childrenByParentId, categoryById, affected);
          }
      }

      private string BuildCodeInMemory(ProductCategory category, Dictionary<long, ProductCategory> categoryById)
      {
          var segment = category.Id.ToString("D8", CultureInfo.InvariantCulture);
          if (!category.ParentId.HasValue)
          {
              return segment;
          }

          if (!categoryById.TryGetValue(category.ParentId.Value, out var parent))
          {
              throw new UserFriendlyException("Parent category was not found.");
          }

          var code = string.IsNullOrWhiteSpace(parent.Code)
              ? segment
              : $"{parent.Code}.{segment}";

          if (code.Length > ProductCategoryConsts.MaxCodeLength)
          {
              throw new UserFriendlyException("Category hierarchy is too deep.");
          }

          return code;
      }
       

       

      

      

      

      

     
     
     

     
}
