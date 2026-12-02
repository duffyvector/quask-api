using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("LookupLists")]
[Audited]
public class LookupList : Entity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(LookupListConsts.MaxCodeLength, MinimumLength = LookupListConsts.MinCodeLength)]
    public virtual string Code { get; set; }

    [StringLength(LookupListConsts.MaxNameLength, MinimumLength = LookupListConsts.MinNameLength)]
    public virtual string Name { get; set; }

    public virtual bool AllowUserAdditions { get; set; }

    [Range(LookupListConsts.MinMaxValueLength, LookupListConsts.MaxMaxValueLength)]
    public virtual int? MaxValueLength { get; set; }

    public virtual string LookupValues { get; set; }

}