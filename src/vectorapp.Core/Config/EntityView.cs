using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

public static class EntityViewConsts
{
    public const int MaxEntityNameLength = 100;
    public const int MaxNameLength = 200;
    public const int MaxSortingLength = 200;
}

[Table("EntityViews")]
public class EntityView : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public long? UserId { get; set; }

    [Required]
    [StringLength(EntityViewConsts.MaxEntityNameLength)]
    public virtual string EntityName { get; set; }

    [Required]
    [StringLength(EntityViewConsts.MaxNameLength)]
    public virtual string Name { get; set; }

    public virtual bool IsDefault { get; set; }

    public virtual bool IsPublic { get; set; }

    /// <summary>
    /// JSON array of column configurations: [{ field, displayName, width, order }]
    /// </summary>
    public virtual string ColumnsJson { get; set; }

    /// <summary>
    /// JSON array of DynamicFilterClause objects saved with this view.
    /// </summary>
    public virtual string FiltersJson { get; set; }

    /// <summary>
    /// Sort expression e.g. "name asc". Stored as a plain string.
    /// </summary>
    [StringLength(EntityViewConsts.MaxSortingLength)]
    public virtual string Sorting { get; set; }
}
