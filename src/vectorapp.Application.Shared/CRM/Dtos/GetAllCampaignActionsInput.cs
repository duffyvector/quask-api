using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllCampaignActionsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public string DescriptionFilter { get; set; }

		public int? ActionTypeFilter { get; set; }

public int? MaxDayFilter { get; set; }
								 public int? MinDayFilter { get; set; }
								public string TimeFilter { get; set; }


		 public string HTMLTemplateNameFilter { get; set; }

		 		 public string MessageTemplateNameFilter { get; set; }

		 		 public string UserNameFilter { get; set; }

		 		 public string CampaignNameFilter { get; set; }

		 		 public string CampaignName1Filter { get; set; }

		 		 public string GroupNameFilter { get; set; }

		 
}
