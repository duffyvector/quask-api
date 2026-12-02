using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("Panels")]
public class Panel : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    public virtual string Header { get; set; }

    public virtual string Settings { get; set; }

    public virtual string Footer { get; set; }

    [Required]
    [StringLength(PanelConsts.MaxNameLength, MinimumLength = PanelConsts.MinNameLength)]
    public virtual string Name { get; set; }

    [Required]
    [StringLength(30, MinimumLength = 1)]
    public virtual string DisplayType { get; set; }


    public virtual Guid? DashboardId { get; set; }

    [ForeignKey("DashboardId")]
    public MyDashboard DashboardFk { get; set; }
    public virtual string HtmlTemplate { get; set; }

}