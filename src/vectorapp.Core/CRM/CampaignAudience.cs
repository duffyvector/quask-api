using vectorapp.crm;
using vectorapp.Authorization.Users;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.crm;

[Table("CampaignAudiences")]
public class CampaignAudience : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		public virtual AddType AddType { get; set; }
		
		public virtual DateTime ExitDtm { get; set; }
		
		public virtual Guid SuccessRelatedId { get; set; }
		
		[Required]
		public virtual bool Success { get; set; }
		

								public virtual Guid? ContactId { get; set; }
								
								[ForeignKey("ContactId")]
								public Contact ContactFk { get; set; }
							
								public virtual Guid? CampaignId { get; set; }
								
								[ForeignKey("CampaignId")]
								public Campaign CampaignFk { get; set; }
							
								public virtual long? AddedByUserId { get; set; }
								
								[ForeignKey("AddedByUserId")]
								public User AddedByUserFk { get; set; }
							
}
