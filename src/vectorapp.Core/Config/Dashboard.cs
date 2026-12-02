using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("Dashboards")]
public class MyDashboard : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(DashboardConsts.MaxTitleLength, MinimumLength = DashboardConsts.MinTitleLength)]
    public virtual string Title { get; set; }

    public virtual string Subheading { get; set; }
    public virtual DateSelectorType DateSelector { get; set; }

    /// <summary>JSON array of dashboard dynamic parameter definitions (name, sqlParameter, type, staticList).</summary>
    public virtual string DynamicParameter { get; set; }

}
