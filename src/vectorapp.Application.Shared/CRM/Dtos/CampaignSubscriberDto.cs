


using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class CampaignSubscriberDto : EntityDto<Guid>
{

		 public Guid? ContactId { get; set; }

		 		 public long? SubscriberUserId { get; set; }

		 
}
