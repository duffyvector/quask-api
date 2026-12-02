using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace vectorapp.Configuration;

/// <summary>
/// Junction table to manage role-based access to dashboards.
/// Links a Dashboard to a Role to control which roles can access which dashboards.
/// </summary>
[Table("DashboardRoles")]
public class DashboardRole : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    /// <summary>
    /// Foreign key to the Dashboard
    /// </summary>
    [Required]
    public virtual Guid DashboardId { get; set; }

    /// <summary>
    /// Foreign key to the Role
    /// </summary>
    [Required]
    public virtual int RoleId { get; set; }

}
