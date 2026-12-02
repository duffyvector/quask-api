using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("OpportunitySources")]
    [Audited]
public class OpportunitySource : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(OpportunitySourceConsts.MaxNameLength, MinimumLength = OpportunitySourceConsts.MinNameLength)]
		public virtual string Name { get; set; }
		
		public virtual DateTime? StartDtm { get; set; }
		
		public virtual DateTime? EndDtm { get; set; }
		
		[Required]
		[StringLength(OpportunitySourceConsts.MaxCategoryLength, MinimumLength = OpportunitySourceConsts.MinCategoryLength)]
		public virtual string Category { get; set; }
		

}
