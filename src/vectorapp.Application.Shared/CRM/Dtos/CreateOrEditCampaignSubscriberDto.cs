


using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateOrEditCampaignSubscriberDto : EntityDto<Guid?>
{

		 public Guid? ContactId { get; set; }
		 
		 		 public long? SubscriberUserId { get; set; }
		 
		 
}
