using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Configuration;

/// <summary>
/// Junction table to manage role-based access to datasets.
/// Links a Dataset to a Role to control which roles can access which datasets.
/// </summary>
[Table("DatasetRoles")]
public class DatasetRole : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    /// <summary>
    /// Foreign key to the Dataset
    /// </summary>
    [Required]
    public virtual Guid DatasetId { get; set; }

    /// <summary>
    /// Foreign key to the Role
    /// </summary>
    [Required]
    public virtual int RoleId { get; set; }

}
