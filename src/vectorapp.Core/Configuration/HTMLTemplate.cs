using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("HTMLTemplates")]
[Audited]
public class HTMLTemplate : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(HTMLTemplateConsts.MaxNameLength, MinimumLength = HTMLTemplateConsts.MinNameLength)]
    public virtual string Name { get; set; }

    public virtual string HTML { get; set; }

    public virtual string Json { get; set; }
    public virtual Guid? TemplateRecordTypeId { get; set; }
    public TemplateRecordType TemplateRecordTypeFk { get; set; }

    public virtual bool IsActive { get; set; }
    public virtual bool IsAutomated { get; set; }

}