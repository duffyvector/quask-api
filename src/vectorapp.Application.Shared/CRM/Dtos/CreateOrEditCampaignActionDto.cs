using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateOrEditCampaignActionDto : EntityDto<Guid?>
{

		[Required]
		[StringLength(CampaignActionConsts.MaxDescriptionLength, MinimumLength = CampaignActionConsts.MinDescriptionLength)]
		public string Description { get; set; }
		
		
		[Required]
		public ActionType ActionType { get; set; }
		
		
		[Required]
		public int Day { get; set; }
		
		
		[Required]
		[StringLength(CampaignActionConsts.MaxTimeLength, MinimumLength = CampaignActionConsts.MinTimeLength)]
		public string Time { get; set; }
		
		
		[StringLength(CampaignActionConsts.MaxTaskSubjectLength, MinimumLength = CampaignActionConsts.MinTaskSubjectLength)]
		public string TaskSubject { get; set; }
		
		
		public TaskStatus TaskStatus { get; set; }
		
		
		public GroupOrUser GroupOrUser { get; set; }
		
		
		[Required]
		public int TaskDueDays { get; set; }
		
		
		[StringLength(CampaignActionConsts.MaxTaskDueTimeLength, MinimumLength = CampaignActionConsts.MinTaskDueTimeLength)]
		public string TaskDueTime { get; set; }
		
		
		 public Guid? EmailTemplateId { get; set; }
		 
		 		 public Guid? MessageTemplateId { get; set; }
		 
		 		 public long? TaskUserId { get; set; }
		 
		 		 public Guid CampaignId { get; set; }
		 
		 		 public Guid? MoveToCampaignId { get; set; }
		 
		 		 public Guid? GroupId { get; set; }
		 
		 
}
