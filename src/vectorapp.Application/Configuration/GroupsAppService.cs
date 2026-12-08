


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

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Administration_Groups)]
public class GroupsAppService(
					
                IRepository<Group, Guid> groupRepository
            
					
					
					
                )
             : vectorappAppServiceBase, IGroupsAppService
{
     
				private readonly IRepository<Group, Guid> _groupRepository = groupRepository;

				
				
				
            

     public virtual async Task<PagedResultDto<GetGroupForViewDto>> GetAll(GetAllGroupsInput input)
     {
        var filteredGroups = ApplyFilters(_groupRepository.GetAll(), input);

        var groups = from o in filteredGroups
            select new
            {
              
                                o.Name,
              Id = o.Id
            };

        var pagedAndFilteredGroups = groups
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredGroups.CountAsync();

        var dbList = await pagedAndFilteredGroups.ToListAsync();
        var results = new List<GetGroupForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetGroupForViewDto()
            {
                Group = new GroupDto
                {
                   
                                Name = o.Name,
                    Id = o.Id,
                }
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetGroupForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetGroupForViewDto> GetGroupForView(EntityDto<Guid> input)
         {
            var group = await _groupRepository.GetAsync(input.Id);

            var output = new GetGroupForViewDto { Group = ObjectMapper.Map<GroupDto>(group) };
			
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_Groups_Edit)]
     public virtual async Task<GetGroupForEditOutput> GetGroupForEdit(EntityDto<Guid> input)
     {
        var group = await _groupRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetGroupForEditOutput {Group = ObjectMapper.Map<CreateOrEditGroupDto>(group)};
        
        
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditGroupDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Groups_Create)]
     protected virtual async Task Create(CreateOrEditGroupDto input)
     {
        var group = ObjectMapper.Map<Group>(input);

        
			if (AbpSession.TenantId != null)
			{
				group.TenantId = (int?) AbpSession.TenantId;
			}
		

        await _groupRepository.InsertAsync(group);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Groups_Edit)]
     protected virtual async Task Update(CreateOrEditGroupDto input)
     {
        var group = await _groupRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, group);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Groups_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _groupRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<Group> ApplyFilters(IQueryable<Group> query, GetAllGroupsInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter));
      }
       

       

      

      

      

      

     
     
     

     
}
