using vectorapp.Authorization.Users;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("GroupMembers")]
public class GroupMember : FullAuditedEntity<Guid> , IMustHaveTenant
{
			public int TenantId { get; set; }
			


								public virtual long UserId { get; set; }
								
								[ForeignKey("UserId")]
								public User UserFk { get; set; }
							
								public virtual Guid GroupId { get; set; }
								
								[ForeignKey("GroupId")]
								public Group GroupFk { get; set; }
							
}
