using vectorapp.crm;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("Campaigns")]
    [Audited]
public class Campaign : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(CampaignConsts.MaxNameLength, MinimumLength = CampaignConsts.MinNameLength)]
		public virtual string Name { get; set; }
		
		[StringLength(CampaignConsts.MaxDescriptionLength, MinimumLength = CampaignConsts.MinDescriptionLength)]
		public virtual string Description { get; set; }
		
		[Required]
		public virtual CampaignType CampaignType { get; set; }
		
		[Required]
		public virtual CampaignEntityType CampaignEntityType { get; set; }
		
		[Required]
		public virtual CampaignStatus CampaignStatus { get; set; }
		

}
