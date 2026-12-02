using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Dynamic;

public static class EntityFieldOverrideConsts
{
    public const int MaxEntityNameLength = 100;
    public const int MaxFieldNameLength = 100;
}

[Table("EntityFieldOverrides")]
public class EntityFieldOverride : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(EntityFieldOverrideConsts.MaxEntityNameLength)]
    public virtual string EntityName { get; set; }

    [Required]
    [StringLength(EntityFieldOverrideConsts.MaxFieldNameLength)]
    public virtual string FieldName { get; set; }

    public virtual bool? IsSearchableOverride { get; set; }

    public virtual bool? IsFilterableOverride { get; set; }

    public virtual bool? IsSortableOverride { get; set; }

    public virtual bool? IsVisibleOverride { get; set; }

    public virtual bool? IsSensitiveOverride { get; set; }
}
