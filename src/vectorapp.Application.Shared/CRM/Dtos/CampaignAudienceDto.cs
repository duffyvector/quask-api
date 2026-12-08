using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class CampaignAudienceDto : EntityDto<Guid>
{
		public AddType AddType { get; set; }

		public bool Success { get; set; }


		 public Guid? ContactId { get; set; }

		 		 public Guid? CampaignId { get; set; }

		 		 public long? AddedByUserId { get; set; }

		 
}
