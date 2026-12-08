using vectorapp.crm;



using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateCampaignForLookupInput
{

		[Required]
		[StringLength(CampaignConsts.MaxNameLength, MinimumLength = CampaignConsts.MinNameLength)]
		public string Name { get; set; }

		
		[StringLength(CampaignConsts.MaxDescriptionLength, MinimumLength = CampaignConsts.MinDescriptionLength)]
		public string Description { get; set; }

		
		[Required]
		public CampaignType CampaignType { get; set; }

		
		[Required]
		public CampaignEntityType CampaignEntityType { get; set; }

		
		[Required]
		public CampaignStatus CampaignStatus { get; set; }

		
}
