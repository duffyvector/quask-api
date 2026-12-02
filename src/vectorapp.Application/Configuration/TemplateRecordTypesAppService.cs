


using System;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Dtos;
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

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Administration_TemplateRecordTypes)]
public class TemplateRecordTypesAppService(
					
                IRepository<TemplateRecordType, Guid> templateRecordTypeRepository,
                IReferenceDataCacheManager referenceDataCacheManager




                )
             : vectorappAppServiceBase, ITemplateRecordTypesAppService
{
     
				private readonly IRepository<TemplateRecordType, Guid> _templateRecordTypeRepository = templateRecordTypeRepository;
                private readonly IReferenceDataCacheManager _referenceDataCacheManager = referenceDataCacheManager;

				
				
				
            

     public virtual async Task<PagedResultDto<GetTemplateRecordTypeForViewDto>> GetAll(GetAllTemplateRecordTypesInput input)
     {
        var filteredTemplateRecordTypes = ApplyFilters(_templateRecordTypeRepository.GetAll(), input);

        var templateRecordTypes = from o in filteredTemplateRecordTypes
            select new
            {
              
                                o.Name,
              Id = o.Id
            };

        var pagedAndFilteredTemplateRecordTypes = templateRecordTypes
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredTemplateRecordTypes.CountAsync();

        var dbList = await pagedAndFilteredTemplateRecordTypes.ToListAsync();
        var results = new List<GetTemplateRecordTypeForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetTemplateRecordTypeForViewDto()
            {
                TemplateRecordType = new TemplateRecordTypeDto
                {
                   
                                Name = o.Name,
                    Id = o.Id,
                }
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetTemplateRecordTypeForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetTemplateRecordTypeForViewDto> GetTemplateRecordTypeForView(EntityDto<Guid> input)
         {
            var templateRecordType = await _templateRecordTypeRepository.GetAsync(input.Id);

            var output = new GetTemplateRecordTypeForViewDto { TemplateRecordType = ObjectMapper.Map<TemplateRecordTypeDto>(templateRecordType) };
			
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_TemplateRecordTypes_Edit)]
     public virtual async Task<GetTemplateRecordTypeForEditOutput> GetTemplateRecordTypeForEdit(EntityDto<Guid> input)
     {
        var templateRecordType = await _templateRecordTypeRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetTemplateRecordTypeForEditOutput {TemplateRecordType = ObjectMapper.Map<CreateOrEditTemplateRecordTypeDto>(templateRecordType)};
        
        
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditTemplateRecordTypeDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_TemplateRecordTypes_Create)]
     protected virtual async Task Create(CreateOrEditTemplateRecordTypeDto input)
     {
        var templateRecordType = ObjectMapper.Map<TemplateRecordType>(input);

        
			if (AbpSession.TenantId != null)
			{
				templateRecordType.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _templateRecordTypeRepository.InsertAsync(templateRecordType);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_TemplateRecordTypes_Edit)]
     protected virtual async Task Update(CreateOrEditTemplateRecordTypeDto input)
     {
        var templateRecordType = await _templateRecordTypeRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, templateRecordType);
         await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_TemplateRecordTypes_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _templateRecordTypeRepository.DeleteAsync(input.Id);
         await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
      }

      

      

      

      

      

      

       

      
      private IQueryable<TemplateRecordType> ApplyFilters(IQueryable<TemplateRecordType> query, GetAllTemplateRecordTypesInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.Json.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter));
      }
       

       

      

      

      

      

     
     
     

     
}
