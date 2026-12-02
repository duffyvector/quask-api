using vectorapp.Configuration;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("PanelPrompts")]
public class PanelPrompt : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public virtual Guid? PromptId { get; set; }

    [ForeignKey("PromptId")]
    public Prompt PromptFk { get; set; }

    public virtual Guid? PanelId { get; set; }

    [ForeignKey("PanelId")]
    public Panel PanelFk { get; set; }

}