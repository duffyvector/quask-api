using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.crm;

public static class RecentItemConsts
{
    public const int MaxEntityTypeLength = 64;
    public const int MaxLabelLength = 256;
}

[Table("RecentItems")]
public class RecentItem : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    public long UserId { get; set; }

    [Required]
    [StringLength(RecentItemConsts.MaxEntityTypeLength)]
    public string EntityType { get; set; }

    [Required]
    public Guid EntityId { get; set; }

    [Required]
    [StringLength(RecentItemConsts.MaxLabelLength)]
    public string Label { get; set; }

    public Guid? RelatedEntityId { get; set; }

    public DateTime LastOpenedUtc { get; set; }
}
