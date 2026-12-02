using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("EmailTemplates")]
[Audited]
public class EmailTemplate : Entity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(EmailTemplateConsts.MaxNameLength, MinimumLength = EmailTemplateConsts.MinNameLength)]
    public virtual string Name { get; set; }

    public virtual string Json { get; set; }

    public virtual string Html { get; set; }

    [Required]
    [StringLength(EmailTemplateConsts.MaxSubjectLength, MinimumLength = EmailTemplateConsts.MinSubjectLength)]
    public virtual string Subject { get; set; }

    public virtual string Attachments { get; set; }

    public virtual string Cc { get; set; }

}