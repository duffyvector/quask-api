using vectorapp.crm;
using vectorapp.Configuration;
using vectorapp.Configuration;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("CampaignActions")]
    [Audited]
public class CampaignAction : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(CampaignActionConsts.MaxDescriptionLength, MinimumLength = CampaignActionConsts.MinDescriptionLength)]
		public virtual string Description { get; set; }
		
		[Required]
		public virtual ActionType ActionType { get; set; }
		
		[Required]
		public virtual int Day { get; set; }
		
		[Required]
		[StringLength(CampaignActionConsts.MaxTimeLength, MinimumLength = CampaignActionConsts.MinTimeLength)]
		public virtual string Time { get; set; }
		
		[StringLength(CampaignActionConsts.MaxTaskSubjectLength, MinimumLength = CampaignActionConsts.MinTaskSubjectLength)]
		public virtual string TaskSubject { get; set; }
		
		public virtual TaskStatus TaskStatus { get; set; }
		
		public virtual GroupOrUser GroupOrUser { get; set; }
		
		[Required]
		public virtual int TaskDueDays { get; set; }
		
		[StringLength(CampaignActionConsts.MaxTaskDueTimeLength, MinimumLength = CampaignActionConsts.MinTaskDueTimeLength)]
		public virtual string TaskDueTime { get; set; }
		

								public virtual Guid? EmailTemplateId { get; set; }
								
								[ForeignKey("EmailTemplateId")]
								public HTMLTemplate EmailTemplateFk { get; set; }
							
								public virtual Guid? MessageTemplateId { get; set; }
								
								[ForeignKey("MessageTemplateId")]
								public MessageTemplate MessageTemplateFk { get; set; }
							
								public virtual long? TaskUserId { get; set; }
								
								[ForeignKey("TaskUserId")]
								public User TaskUserFk { get; set; }
							
								public virtual Guid CampaignId { get; set; }
								
								[ForeignKey("CampaignId")]
								public Campaign CampaignFk { get; set; }
							
								public virtual Guid? MoveToCampaignId { get; set; }
								
								[ForeignKey("MoveToCampaignId")]
								public Campaign MoveToCampaignFk { get; set; }
							
								public virtual Guid? GroupId { get; set; }
								
								[ForeignKey("GroupId")]
								public Group GroupFk { get; set; }
							
}
