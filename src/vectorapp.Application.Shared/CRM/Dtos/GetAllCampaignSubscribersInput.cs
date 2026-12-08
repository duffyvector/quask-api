using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllCampaignSubscribersInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }


		 public string ContactFirstNameFilter { get; set; }

		 		 public string UserNameFilter { get; set; }

		 
}
