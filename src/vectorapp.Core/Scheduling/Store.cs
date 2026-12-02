using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Scheduling;

[Table("Stores")]
public class Store : FullAuditedEntity<int>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    public virtual int CountyId { get; set; }

    [ForeignKey("CountyId")]
    public virtual County CountyFk { get; set; }

    [Required]
    [StringLength(StoreConsts.MaxStoreNameLength, MinimumLength = StoreConsts.MinStoreNameLength)]
    public virtual string Name { get; set; }

    [StringLength(StoreConsts.MaxAddressLength)]
    public virtual string Address { get; set; }

    [StringLength(StoreConsts.MaxPhoneLength)]
    public virtual string Phone { get; set; }

    [StringLength(StoreConsts.MaxEmailLength)]
    public virtual string Email { get; set; }

    public virtual decimal? Latitude { get; set; }

    public virtual decimal? Longitude { get; set; }

    public virtual bool IsActive { get; set; } = true;

    [StringLength(StoreConsts.MaxDescriptionLength)]
    public virtual string Description { get; set; }
}
