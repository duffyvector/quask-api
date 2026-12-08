using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateOrEditCampaignAudienceDto : EntityDto<Guid?>
{

		[Required]
		public AddType AddType { get; set; }
		
		
		public DateTime ExitDtm { get; set; }
		
		
		[Required]
		public bool Success { get; set; }
		
		
		 public Guid? ContactId { get; set; }
		 
		 		 public Guid? CampaignId { get; set; }
		 
		 		 public long? AddedByUserId { get; set; }
		 
		 
}
