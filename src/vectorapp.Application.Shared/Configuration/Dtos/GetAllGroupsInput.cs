using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllGroupsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public string NameFilter { get; set; }



}
