using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllGroupMembersInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }


		 public string UserSurnameFilter { get; set; }

		 		 public string GroupNameFilter { get; set; }

		 
}
