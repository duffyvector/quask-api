using vectorapp.Authorization.Users;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("CampaignSubscribers")]
    [Audited]
public class CampaignSubscriber : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			


								public virtual Guid? ContactId { get; set; }
								
								[ForeignKey("ContactId")]
								public Contact ContactFk { get; set; }
							
								public virtual long? SubscriberUserId { get; set; }
								
								[ForeignKey("SubscriberUserId")]
								public User SubscriberUserFk { get; set; }
							
}
