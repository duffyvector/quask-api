using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("Groups")]
public class Group : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(GroupConsts.MaxNameLength, MinimumLength = GroupConsts.MinNameLength)]
		public virtual string Name { get; set; }
		

}
