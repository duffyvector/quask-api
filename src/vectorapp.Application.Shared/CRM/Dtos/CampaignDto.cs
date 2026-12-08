using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class CampaignDto : EntityDto<Guid>
{
		public string Name { get; set; }

		public string Description { get; set; }

		public CampaignType CampaignType { get; set; }

		public CampaignEntityType CampaignEntityType { get; set; }

		public CampaignStatus CampaignStatus { get; set; }



}
