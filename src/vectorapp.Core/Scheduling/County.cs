using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Scheduling;

[Table("Counties")]
public class County : FullAuditedEntity<int>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(PostalCodeConsts.MaxPostalCodeLength, MinimumLength = PostalCodeConsts.MinPostalCodeLength)]
    public virtual string PostalCode { get; set; }

    [Required]
    [StringLength(CountyConsts.MaxCountyNameLength, MinimumLength = CountyConsts.MinCountyNameLength)]
    public virtual string Name { get; set; }

    [Required]
    [StringLength(2, MinimumLength = 2)]
    public virtual string State { get; set; }

    [StringLength(CountyConsts.MaxDescriptionLength)]
    public virtual string Description { get; set; }

    public virtual bool IsActive { get; set; } = true;

    // Navigation property
    public virtual ICollection<Store> Stores { get; set; } = new List<Store>();
}
