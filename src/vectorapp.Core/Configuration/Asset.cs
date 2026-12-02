using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("Assets")]
public class Asset : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(AssetConsts.MaxCategoryLength, MinimumLength = AssetConsts.MinCategoryLength)]
    public virtual string Category { get; set; }

    [StringLength(AssetConsts.MaxNameLength, MinimumLength = AssetConsts.MinNameLength)]
    public virtual string Name { get; set; }
    //File

    public virtual Guid? Document { get; set; } //File, (BinaryObjectId)

}