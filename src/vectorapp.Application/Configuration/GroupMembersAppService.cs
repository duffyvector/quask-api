using vectorapp.Authorization.Users;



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

[AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers)]
public class GroupMembersAppService(
					
                IRepository<GroupMember, Guid> groupMemberRepository
            
					
					
						, IRepository<User,long> lookupUserRepository
					
						, IRepository<Group,Guid> lookupGroupRepository
					
					
                )
             : vectorappAppServiceBase, IGroupMembersAppService
{
     
				private readonly IRepository<GroupMember, Guid> _groupMemberRepository = groupMemberRepository;

				
				
						private readonly IRepository<User,long> _lookupUserRepository = lookupUserRepository;
					
						private readonly IRepository<Group,Guid> _lookupGroupRepository = lookupGroupRepository;
					
				
            

     public virtual async Task<PagedResultDto<GetGroupMemberForViewDto>> GetAll(GetAllGroupMembersInput input)
     {
        var filteredGroupMembers = ApplyFilters(_groupMemberRepository.GetAll()
						.Include( e => e.UserFk)
						.Include( e => e.GroupFk), input);

        var groupMembers = from o in filteredGroupMembers
                         join o1 in _lookupUserRepository.GetAll() on o.UserId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupGroupRepository.GetAll() on o.GroupId equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
            select new
            {
              
              Id = o.Id,
                         	UserId = o.UserId,
                         	GroupId = o.GroupId,
                         	UserSurname = s1 == null || s1.Surname == null ? "" : s1.Surname.ToString(),
                         	GroupName = s2 == null || s2.Name == null ? "" : s2.Name.ToString()
            };

        var pagedAndFilteredGroupMembers = groupMembers
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredGroupMembers.CountAsync();

        var dbList = await pagedAndFilteredGroupMembers.ToListAsync();
        var results = new List<GetGroupMemberForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetGroupMemberForViewDto()
            {
                GroupMember = new GroupMemberDto
                {
                   
                    Id = o.Id,
                    UserId = o.UserId,
                    GroupId = o.GroupId,
                },
                         	UserSurname = o.UserSurname,
                         	GroupName = o.GroupName
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetGroupMemberForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetGroupMemberForViewDto> GetGroupMemberForView(EntityDto<Guid> input)
         {
            var groupMember = await _groupMemberRepository.GetAsync(input.Id);

            var output = new GetGroupMemberForViewDto { GroupMember = ObjectMapper.Map<GroupMemberDto>(groupMember) };
			
							if (output.GroupMember.UserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.GroupMember.UserId);
								output.UserSurname = _lookupUser?.Surname.ToString();
							}
						
							if (output.GroupMember.GroupId != null)
							{
								var _lookupGroup = await _lookupGroupRepository.FirstOrDefaultAsync((Guid)output.GroupMember.GroupId);
								output.GroupName = _lookupGroup?.Name.ToString();
							}
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers_Edit)]
     public virtual async Task<GetGroupMemberForEditOutput> GetGroupMemberForEdit(EntityDto<Guid> input)
     {
        var groupMember = await _groupMemberRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetGroupMemberForEditOutput {GroupMember = ObjectMapper.Map<CreateOrEditGroupMemberDto>(groupMember)};
        
        
							if (output.GroupMember.UserId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.GroupMember.UserId);
								output.UserSurname = _lookupUser?.Surname.ToString();
							}
						
							if (output.GroupMember.GroupId != null)
							{
								var _lookupGroup = await _lookupGroupRepository.FirstOrDefaultAsync((Guid)output.GroupMember.GroupId);
								output.GroupName = _lookupGroup?.Name.ToString();
							}
						
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditGroupMemberDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers_Create)]
     protected virtual async Task Create(CreateOrEditGroupMemberDto input)
     {
        var groupMember = ObjectMapper.Map<GroupMember>(input);

        
			if (AbpSession.TenantId != null)
			{
				groupMember.TenantId = (int) AbpSession.TenantId;
			}
		

        await _groupMemberRepository.InsertAsync(groupMember);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers_Edit)]
     protected virtual async Task Update(CreateOrEditGroupMemberDto input)
     {
        var groupMember = await _groupMemberRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, groupMember);
         
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _groupMemberRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<GroupMember> ApplyFilters(IQueryable<GroupMember> query, GetAllGroupMembersInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false )
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurnameFilter), e => e.UserFk != null && e.UserFk.Surname == input.UserSurnameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.GroupNameFilter), e => e.GroupFk != null && e.GroupFk.Name == input.GroupNameFilter);
      }
       

       

      

      

		[AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers)]
         public async Task<PagedResultDto<GroupMemberUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupUserRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Surname != null && e.Surname.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var userList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<GroupMemberUserLookupTableDto>();
			foreach(var user in userList){
				lookupTableDtoList.Add(new GroupMemberUserLookupTableDto
				{
					Id = user.Id,
					DisplayName =  user.Surname.ToString()
				});
			}

            return new PagedResultDto<GroupMemberUserLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers)]
         public async Task<PagedResultDto<GroupMemberGroupLookupTableDto>> GetAllGroupForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupGroupRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var groupList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<GroupMemberGroupLookupTableDto>();
			foreach(var group in groupList){
				lookupTableDtoList.Add(new GroupMemberGroupLookupTableDto
				{
					Id = group.Id.ToString(),
					DisplayName =  group.Name.ToString()
				});
			}

            return new PagedResultDto<GroupMemberGroupLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

      

		[AbpAuthorize(AppPermissions.Pages_Administration_GroupMembers_Create)]
         public async Task<GroupMemberGroupLookupTableDto> CreateGroupForLookup(CreateGroupForLookupInput input)
         {
            var group = ObjectMapper.Map<Group>(input);

            await _lookupGroupRepository.InsertAsync(group);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new GroupMemberGroupLookupTableDto
            {
                Id = group.Id.ToString(),
                DisplayName = group.Name.ToString()
            };
         }

      

     
     
     

     
}
