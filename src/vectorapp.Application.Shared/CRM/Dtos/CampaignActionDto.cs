using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class CampaignActionDto : EntityDto<Guid>
{
		public string Description { get; set; }

		public ActionType ActionType { get; set; }

		public int Day { get; set; }

		public string Time { get; set; }


		 public Guid? EmailTemplateId { get; set; }

		 		 public Guid? MessageTemplateId { get; set; }

		 		 public long? TaskUserId { get; set; }

		 		 public Guid CampaignId { get; set; }

		 		 public Guid? MoveToCampaignId { get; set; }

		 		 public Guid? GroupId { get; set; }

		 
}
