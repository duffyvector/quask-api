using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllCampaignsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public string NameFilter { get; set; }

		public string DescriptionFilter { get; set; }

		public int? CampaignTypeFilter { get; set; }

		public int? CampaignEntityTypeFilter { get; set; }

		public int? CampaignStatusFilter { get; set; }



}
