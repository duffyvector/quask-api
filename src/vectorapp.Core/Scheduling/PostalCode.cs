using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Scheduling;

[Table("PostalCodes")]
public class PostalCode : FullAuditedEntity<int>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(PostalCodeConsts.MaxPostalCodeLength, MinimumLength = PostalCodeConsts.MinPostalCodeLength)]
    public virtual string Code { get; set; }

    [StringLength(PostalCodeConsts.MaxDescriptionLength)]
    public virtual string Description { get; set; }

    public virtual bool IsActive { get; set; } = true;

    // Navigation property
    public virtual ICollection<County> Counties { get; set; } = new List<County>();
}
